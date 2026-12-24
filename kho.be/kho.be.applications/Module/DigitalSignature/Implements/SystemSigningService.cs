using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.DigitalSignature.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text.Json;

namespace kho.be.applications.Module.DigitalSignature.Implements
{
    public class SystemSigningService : BaseService, ISystemSigningService
    {
        private readonly ISigningBatchService _signingBatchService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IServiceProvider _serviceProvider;

        public SystemSigningService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SystemSigningService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISigningBatchService signingBatchService, IBackgroundTaskService backgroundTaskService, IFileStorageExternal fileStorageExternal, IServiceProvider serviceProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _signingBatchService = signingBatchService;
            _backgroundTaskService = backgroundTaskService;
            _fileStorageExternal = fileStorageExternal;
            _serviceProvider = serviceProvider;
        }

        // Số văn bản trong kho của lần nạp và lô ký đang dở (nếu có) để hộp ký hiện trước khi tạo lô
        public AccessionSigningSummaryDto FindAccessionSummary(int accessionId)
        {
            _logger.LogInformation($"{nameof(FindAccessionSummary)} accessionId={accessionId}");
            var accession = _khoDbContext.Accessions.AsNoTracking().FirstOrDefault(a => a.Id == accessionId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorAccessionNotFound);
            return new AccessionSigningSummaryDto
            {
                AccessionId = accession.Id,
                AccessionNo = accession.AccessionNo,
                DocumentCount = FindSignableDocuments(_khoDbContext, accessionId).Count(),
                OpenSigningBatchId = FindOpenAccessionBatchId(accessionId),
            };
        }

        // Tạo lô ký rỗng rồi giao tác vụ nền kiểm từng tệp: tệp đã có chữ ký giữ nguyên, tệp chưa ký đưa vào lô
        public CreateAccessionSigningBatchResultDto CreateForAccession(CreateAccessionSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(CreateForAccession)} dto={JsonSerializer.Serialize(dto)}");
            var accession = _khoDbContext.Accessions.AsNoTracking().FirstOrDefault(a => a.Id == dto.AccessionId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorAccessionNotFound);
            // Gửi lại cùng RequestId (bấm lại, mạng chập chờn) thì trả lô và tác vụ cũ, không tạo lô mới
            var currentUserId = getCurrentUserId();
            var resent = _khoDbContext.BackgroundTasks.AsNoTracking()
                .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_SYSTEM_SIGNING_PREPARE)
                .Select(t => new { t.Id, t.ParametersJson })
                .FirstOrDefault();
            if (resent != null)
            {
                return new CreateAccessionSigningBatchResultDto
                {
                    SigningBatchId = JsonSerializer.Deserialize<SystemSigningPrepareParametersDto>(resent.ParametersJson)!.SigningBatchId,
                    BackgroundTaskId = resent.Id,
                };
            }
            if (!FindSignableDocuments(_khoDbContext, accession.Id).Any())
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorAccessionNoDocument);
            }
            if (FindOpenAccessionBatchId(accession.Id) != null)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorAccessionHasOpenBatch);
            }

            EnsureNotCopyTemplate(dto.TemplateId);
            var signingBatch = _signingBatchService.Create(new CreateSigningBatchDto
            {
                TemplateId = dto.TemplateId,
                SignedFolderName = String.Format(SystemSigningConst.ACCESSION_FOLDER_NAME_FORMAT, accession.AccessionNo ?? accession.Id),
            });
            int backgroundTaskId;
            try
            {
                backgroundTaskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SYSTEM_SIGNING_PREPARE, BackgroundTaskConst.REF_TYPE_SIGNING_BATCH,
                    signingBatch.Id.ToString(), dto.RequestId,
                    new SystemSigningPrepareParametersDto { SigningBatchId = signingBatch.Id, AccessionId = accession.Id },
                    String.Format(SystemSigningConst.PREPARE_EXCLUSIVE_KEY_FORMAT, accession.Id));
            }
            catch
            {
                // Không giao được tác vụ (đang chuẩn bị lô khác cho lần nạp này): bỏ lô rỗng vừa tạo
                RemoveEmptyBatch(signingBatch.Id);
                throw;
            }
            // Hai lần gửi cùng RequestId chạy song song: lần sau nhận lại tác vụ của lần trước, bỏ lô vừa tạo thừa
            var parametersJson = _khoDbContext.BackgroundTasks.AsNoTracking().Where(t => t.Id == backgroundTaskId).Select(t => t.ParametersJson).First();
            var queuedBatchId = JsonSerializer.Deserialize<SystemSigningPrepareParametersDto>(parametersJson)!.SigningBatchId;
            if (queuedBatchId != signingBatch.Id)
            {
                RemoveEmptyBatch(signingBatch.Id);
            }
            return new CreateAccessionSigningBatchResultDto { SigningBatchId = queuedBatchId, BackgroundTaskId = backgroundTaskId };
        }

        // Lô ký cho văn bản do hệ thống sinh (quyết định, biên bản, bản sao): chép tệp nguồn vào lô để xoá lô không đụng tệp gốc
        public async Task<int> CreateBatch(CreateSystemSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(CreateBatch)} templateId={dto.TemplateId}, sources={dto.Sources.Count}");
            if (dto.Sources.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSystemSigningNoSource);
            }
            if (dto.Sources.Any(s => s.RefType != SystemSigningConst.REF_TYPE_USAGE_COPY))
            {
                EnsureNotCopyTemplate(dto.TemplateId);
            }
            var signingBatch = _signingBatchService.Create(new CreateSigningBatchDto { TemplateId = dto.TemplateId, SignedFolderName = dto.SignedFolderName });
            var order = 0;
            foreach (var source in dto.Sources)
            {
                var pdf = await _fileStorageExternal.DownloadAsync(source.SourceObjectKey);
                var file = NewSourceFile(signingBatch.Id, ++order, source.FileName, pdf);
                await UploadSourceAsync(_fileStorageExternal, file.SourceObjectKey, pdf);
                _khoDbContext.SigningBatchFiles.Add(file);
                _khoDbContext.SaveChanges();
                _khoDbContext.SystemSigningItems.Add(NewItem(file, source.RefType, source.RefId));
                // Số file của lô khớp số file đã lưu kể cả khi tệp sau tải lỗi giữa chừng
                _khoDbContext.SigningBatches.Where(sb => sb.Id == signingBatch.Id).ExecuteUpdate(u => u.SetProperty(sb => sb.TotalFiles, order));
                _khoDbContext.SaveChanges();
            }
            return signingBatch.Id;
        }

        // Mẫu bản sao in chữ "BẢN SAO": ký tài liệu gốc hay văn bản hành chính bằng mẫu này là sai bản chất tài liệu
        private void EnsureNotCopyTemplate(int templateId)
        {
            if (_khoDbContext.Templates.Any(t => t.Id == templateId && t.Kind == TemplateConst.KIND_COPY))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCopyTemplateOnly);
            }
        }

        // Runner gọi sau khi một file chốt Đã ký: giao bản đã ký cho đối tượng nghiệp vụ; lỗi thì ghi lại để xem, không làm hỏng file đã ký
        public async Task ApplySignedFile(int signingBatchFileId)
        {
            var item = _khoDbContext.SystemSigningItems.FirstOrDefault(x => x.SigningBatchFileId == signingBatchFileId && x.AppliedDate == null);
            if (item == null)
            {
                return;
            }
            _logger.LogInformation($"{nameof(ApplySignedFile)} signingBatchFileId={signingBatchFileId}, refType={item.RefType}, refId={item.RefId}");
            var signed = (from f in _khoDbContext.SigningBatchFiles.AsNoTracking()
                          join b in _khoDbContext.SigningBatches.AsNoTracking() on f.SigningBatchId equals b.Id
                          where f.Id == signingBatchFileId && f.Status == SigningBatchFileConst.DONE && f.SignedObjectKey != null
                          select new SignedFileDto
                          {
                              SigningBatchId = b.Id,
                              SigningBatchFileId = f.Id,
                              SignedObjectKey = f.SignedObjectKey!,
                              SignedSha256 = f.SignedSha256 ?? String.Empty,
                              CertificateSubject = b.CertificateSubject,
                              SignedBy = b.CreatedBy,
                          }).FirstOrDefault();
            if (signed == null)
            {
                return;
            }
            try
            {
                // Đánh dấu trước để lần lưu của đối tượng nhận lưu luôn dòng nối: không có cảnh đã đổi văn bản mà dòng nối chưa ghi
                item.AppliedDate = GetVietnamTime();
                item.ApplyError = null;
                var target = _serviceProvider.GetRequiredKeyedService<ISystemSigningTargetService>(item.RefType);
                await target.ApplyAsync(item.RefId, signed);
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ApplySignedFile)} signingBatchFileId={signingBatchFileId}");
                // Bỏ thay đổi dở của đối tượng nhận để chỉ ghi lỗi, không lưu nửa chừng
                _khoDbContext.ChangeTracker.Clear();
                var error = ex.Message.Length > SystemSigningConst.APPLY_ERROR_MAX_LENGTH ? ex.Message[..SystemSigningConst.APPLY_ERROR_MAX_LENGTH] : ex.Message;
                _khoDbContext.SystemSigningItems.Where(x => x.Id == item.Id).ExecuteUpdate(u => u.SetProperty(x => x.ApplyError, error));
            }
        }

        public string? FindLatestSignedObjectKey(string refType, int refId)
        {
            return (from x in _khoDbContext.SystemSigningItems.AsNoTracking()
                    join f in _khoDbContext.SigningBatchFiles.AsNoTracking() on x.SigningBatchFileId equals f.Id
                    where x.RefType == refType && x.RefId == refId && x.AppliedDate != null
                    orderby x.AppliedDate descending, x.Id descending
                    select f.SignedObjectKey).FirstOrDefault();
        }

        // File nguồn của lô (chưa thêm vào DbContext); băm ngay để hồ sơ bằng chứng chứng minh file đã ký là file nguồn
        public static SigningBatchFile NewSourceFile(int signingBatchId, int order, string fileName, byte[] pdf)
        {
            return new SigningBatchFile
            {
                SigningBatchId = signingBatchId,
                Order = order,
                FileName = fileName,
                SourceObjectKey = $"{SigningBatchService.BuildSourceObjectKeyPrefix(signingBatchId)}{Guid.NewGuid():N}{SigningBatchConst.PDF_EXTENSION}",
                SourceSha256 = Convert.ToHexString(SHA256.HashData(pdf)),
                Status = SigningBatchFileConst.PENDING,
            };
        }

        public static SystemSigningItem NewItem(SigningBatchFile file, string refType, int refId)
        {
            return new SystemSigningItem
            {
                SigningBatchId = file.SigningBatchId,
                SigningBatchFileId = file.Id,
                RefType = refType,
                RefId = refId,
            };
        }

        public static async Task UploadSourceAsync(IFileStorageExternal fileStorageExternal, string objectKey, byte[] pdf)
        {
            using var content = new MemoryStream(pdf);
            await fileStorageExternal.UploadPrivateAsync(content, objectKey, SigningBatchConst.PDF_CONTENT_TYPE);
        }

        public static IQueryable<ArchiveDocument> FindSignableDocuments(KhoDbContext khoDbContext, int accessionId)
        {
            return from x in khoDbContext.ArchiveDocuments
                   join d in khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                   where d.AccessionId == accessionId && SystemSigningConst.SIGNABLE_DOSSIER_STATUSES.Contains(d.Status)
                       && x.ObjectKey.EndsWith(SigningBatchConst.PDF_EXTENSION)
                   select x;
        }

        private void RemoveEmptyBatch(int signingBatchId)
        {
            _khoDbContext.SigningBatches.Where(sb => sb.Id == signingBatchId)
                .ExecuteUpdate(u => u.SetProperty(sb => sb.Deleted, true).SetProperty(sb => sb.DeletedDate, GetVietnamTime()).SetProperty(sb => sb.DeletedBy, getCurrentUserId()));
        }

        private int? FindOpenAccessionBatchId(int accessionId)
        {
            return (from x in _khoDbContext.SystemSigningItems
                    join b in _khoDbContext.SigningBatches on x.SigningBatchId equals b.Id
                    join doc in _khoDbContext.ArchiveDocuments on x.RefId equals doc.Id
                    join d in _khoDbContext.ArchiveDossiers on doc.DossierId equals d.Id
                    where x.RefType == SystemSigningConst.REF_TYPE_ARCHIVE_DOCUMENT && d.AccessionId == accessionId
                        && SystemSigningConst.UNFINISHED_BATCH_STATUSES.Contains(b.Status)
                    orderby b.Id descending
                    select (int?)b.Id).FirstOrDefault();
        }
    }
}
