using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.domain.Module.DigitalSignature.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.Json;

namespace kho.be.applications.Module.DigitalSignature.Implements
{
    public class SigningBatchService : BaseService, ISigningBatchService
    {
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly ISigningQueueExternal _signingQueueExternal;
        private readonly ISigningRunService _signingRunService;
        private readonly IOptions<DigitalSignatureSettings> _digitalSignatureSettings;
        private readonly IPermissionService _permissionService;
        private readonly IBackgroundTaskService _backgroundTaskService;

        public SigningBatchService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SigningBatchService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal, ICertificateValidatorExternal certificateValidatorExternal, ISigningQueueExternal signingQueueExternal,
            ISigningRunService signingRunService, IOptions<DigitalSignatureSettings> digitalSignatureSettings, IPermissionService permissionService,
            IBackgroundTaskService backgroundTaskService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _certificateValidatorExternal = certificateValidatorExternal;
            _signingQueueExternal = signingQueueExternal;
            _signingRunService = signingRunService;
            _digitalSignatureSettings = digitalSignatureSettings;
            _permissionService = permissionService;
            _backgroundTaskService = backgroundTaskService;
        }

        // Admin xem mọi lô (lọc được theo người tạo), người khác chỉ lô mình tạo
        public PagingResult<GetListSigningBatchDto> FindPaging(FindPagingSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var ownerUserId = _permissionService.IsAdmin(currentUserId) ? dto.CreatedBy : currentUserId;
            var fromDate = dto.FromDate?.Date;
            var toDateExclusive = dto.ToDate?.Date.AddDays(1);
            var query = from sb in _khoDbContext.SigningBatches.AsNoTracking()
                        join t in _khoDbContext.Templates on sb.TemplateId equals t.Id into templates
                        from t in templates.DefaultIfEmpty()
                        join u in _khoDbContext.Users on sb.CreatedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where (string.IsNullOrEmpty(ownerUserId) || sb.CreatedBy == ownerUserId)
                            && (string.IsNullOrEmpty(dto.Keyword) || sb.SignedFolderName!.Contains(dto.Keyword))
                            && (dto.Status == null || sb.Status == dto.Status)
                            && (fromDate == null || sb.CreatedDate >= fromDate)
                            && (toDateExclusive == null || sb.CreatedDate < toDateExclusive)
                        orderby sb.CreatedDate descending, sb.Id descending
                        select new GetListSigningBatchDto
                        {
                            Id = sb.Id,
                            SignedFolderName = sb.SignedFolderName,
                            TemplateId = sb.TemplateId,
                            TemplateName = t == null ? null : t.Name,
                            CertificateSubject = sb.CertificateSubject,
                            Status = sb.Status,
                            TotalFiles = sb.TotalFiles,
                            SignedFiles = sb.SignedFiles,
                            FailedFiles = sb.FailedFiles,
                            StartedAt = sb.StartedAt,
                            FinishedAt = sb.FinishedAt,
                            CreatedDate = sb.CreatedDate,
                            CreatedByName = u == null ? null : (u.FullName != "" ? u.FullName : u.UserName),
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            return new PagingResult<GetListSigningBatchDto> { Items = items, TotalItems = total };
        }

        // Chi tiết lô: chủ lô hoặc Admin
        public FindSigningBatchByIdDto Find(int id)
        {
            _logger.LogInformation($"{nameof(Find)} id={id}");
            return _mapper.Map<FindSigningBatchByIdDto>(FindViewableSigningBatch(id));
        }

        // Lô đang ký hoặc tạm dừng mới nhất của người dùng, để màn ký mở lại đúng lô
        public FindSigningBatchByIdDto? FindRunning()
        {
            _logger.LogInformation($"{nameof(FindRunning)}");
            var currentUserId = getCurrentUserId();
            var signingBatch = _khoDbContext.SigningBatches.AsNoTracking()
                .Where(sb => sb.CreatedBy == currentUserId && SigningBatchConst.RUNNING_STATUSES.Contains(sb.Status))
                .OrderByDescending(sb => sb.Id)
                .FirstOrDefault();
            return signingBatch == null ? null : _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
        }

        // Danh sách file của lô theo thứ tự tải lên
        public List<GetListSigningBatchFileDto> GetFiles(int id)
        {
            _logger.LogInformation($"{nameof(GetFiles)} id={id}");
            FindViewableSigningBatch(id);
            var files = _khoDbContext.SigningBatchFiles.AsNoTracking()
                .Where(sbf => sbf.SigningBatchId == id)
                .OrderBy(sbf => sbf.Order)
                .ToList();
            return _mapper.Map<List<GetListSigningBatchFileDto>>(files);
        }

        // Tạo lô mới với mẫu chữ ký dùng được và tên thư mục bản ký
        public FindSigningBatchByIdDto Create(CreateSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            EnsureSigningTemplate(dto.TemplateId);
            var signingBatch = new SigningBatch
            {
                TemplateId = dto.TemplateId,
                Status = SigningBatchConst.NEW,
                SignedFolderName = NormalizeSignedFolderName(dto.SignedFolderName),
            };
            _khoDbContext.SigningBatches.Add(signingBatch);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo lô ký {signingBatch.SignedFolderName}",
                null, new { signingBatch.TemplateId, signingBatch.SignedFolderName });
            _khoDbContext.SaveChanges();
            return _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
        }

        // Thêm file PDF vào lô còn mới; kiểm trạng thái trước khi đẩy kho file để không để lại file mồ côi, khoá object Guid để hai đợt song song không ghi đè nhau
        public async Task<FindSigningBatchByIdDto> AddFiles(int id, AddFilesSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(AddFiles)} id={id}, fileCount={dto.Files.Count}");
            var signingBatch = FindOwnedSigningBatch(id);
            if (signingBatch.Status != SigningBatchConst.NEW)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchStarted);
            }
            if (dto.Files.Count > SigningBatchConst.MAX_FILES_PER_UPLOAD)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTooManyUploadFiles);
            }

            var fileNames = _khoDbContext.SigningBatchFiles.Where(sbf => sbf.SigningBatchId == id).Select(sbf => sbf.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var order = _khoDbContext.SigningBatchFiles.IgnoreQueryFilters().Where(sbf => sbf.SigningBatchId == id).Max(sbf => (int?)sbf.Order) ?? 0;
            var maxFileBytes = _digitalSignatureSettings.Value.Files.MaxMegabytes * SigningBatchConst.BYTES_PER_MEGABYTE;
            var skippedFiles = new List<SkippedFileDto>();
            var accepted = new List<(Microsoft.AspNetCore.Http.IFormFile FormFile, int Order, string SourceObjectKey)>();
            foreach (var formFile in dto.Files)
            {
                var rejectReason = FindRejectReason(formFile.FileName, formFile.Length, maxFileBytes, fileNames);
                if (rejectReason != null)
                {
                    skippedFiles.Add(new SkippedFileDto { FileName = formFile.FileName, Reason = rejectReason });
                    continue;
                }
                order++;
                accepted.Add((formFile, order, $"{BuildSourceObjectKeyPrefix(id)}{Guid.NewGuid():N}{SigningBatchConst.PDF_EXTENSION}"));
            }

            // Băm file nguồn ngay lúc nhận để hồ sơ bằng chứng chứng minh được file đã ký là file đã tải lên
            var sourceHashes = new string[accepted.Count];
            await Parallel.ForEachAsync(Enumerable.Range(0, accepted.Count), new ParallelOptions { MaxDegreeOfParallelism = SigningBatchConst.UPLOAD_PARALLELISM },
                async (index, token) =>
                {
                    await using var content = accepted[index].FormFile.OpenReadStream();
                    sourceHashes[index] = Convert.ToHexString(await SHA256.HashDataAsync(content, token));
                    content.Position = 0;
                    await _fileStorageExternal.UploadPrivateAsync(content, accepted[index].SourceObjectKey, SigningBatchConst.PDF_CONTENT_TYPE, token);
                });

            var files = accepted
                .Select((upload, index) => new SigningBatchFile
                {
                    SigningBatchId = id,
                    Order = upload.Order,
                    FileName = upload.FormFile.FileName,
                    SourceObjectKey = upload.SourceObjectKey,
                    SourceSha256 = sourceHashes[index],
                    Status = SigningBatchFileConst.PENDING,
                })
                .ToList();
            signingBatch.TotalFiles += files.Count;
            signingBatch.ModifiedBy = getCurrentUserId();
            signingBatch.ModifiedDate = GetVietnamTime();
            _khoDbContext.SigningBatchFiles.AddRange(files);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_ADD_FILES, AuditLogConstants.ACTION_TYPE_CREATE, $"Thêm {files.Count} file vào lô ký {signingBatch.SignedFolderName}",
                null, new { signingBatch.Id, AddedFiles = files.Count, signingBatch.TotalFiles });
            _khoDbContext.SaveChanges();

            var result = _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
            result.SkippedFiles = skippedFiles;
            return result;
        }

        // Xoá file chờ ký / ký lỗi khỏi lô không đang ký, rồi xoá bản nguồn
        public async Task<FindSigningBatchByIdDto> RemoveFile(int id, int fileId)
        {
            _logger.LogInformation($"{nameof(RemoveFile)} id={id}, fileId={fileId}");
            var signingBatch = FindOwnedSigningBatch(id);
            var file = _khoDbContext.SigningBatchFiles.FirstOrDefault(sbf => sbf.Id == fileId && sbf.SigningBatchId == id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFileNotFound);
            if (signingBatch.Status == SigningBatchConst.SIGNING)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchRunning);
            }
            if (file.Status != SigningBatchFileConst.PENDING && file.Status != SigningBatchFileConst.FAILED)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFileNotDeletable);
            }

            if (file.Status == SigningBatchFileConst.FAILED)
            {
                signingBatch.FailedFiles = Math.Max(0, signingBatch.FailedFiles - 1);
            }
            file.Deleted = true;
            signingBatch.TotalFiles = Math.Max(0, signingBatch.TotalFiles - 1);
            signingBatch.ModifiedBy = getCurrentUserId();
            signingBatch.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_REMOVE_FILE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa file {file.FileName} khỏi lô ký {signingBatch.SignedFolderName}",
                new { signingBatch.Id, FileId = file.Id, file.FileName }, null);
            _khoDbContext.SaveChanges();

            await _fileStorageExternal.DeleteAsync(file.SourceObjectKey);
            return _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
        }

        // Mở phiên ký: người mở đã xác nhận chủ chứng thư, chỉ một lô còn phiên mỗi người, chứng thư phải tin cậy, đúng quyền ký và chưa bị thu hồi
        public async Task<FindSigningBatchByIdDto> OpenSession(int id, OpenSessionSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(OpenSession)} id={id}");
            // Chứng thư công vụ chỉ cấp cho cán bộ / cơ quan nhà nước: người mở phiên phải xác nhận là chủ chứng thư hoặc được cơ quan ủy quyền
            if (!dto.IsOwnerConfirmed)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorOwnerNotConfirmed);
            }
            var currentUserId = getCurrentUserId();
            var signingBatch = FindOwnedSigningBatch(id);
            EnsureSigningTemplate(signingBatch.TemplateId);
            var otherBatchIds = _khoDbContext.SigningBatches
                .Where(sb => sb.CreatedBy == currentUserId && sb.Id != id && SigningBatchConst.SESSION_CAPABLE_STATUSES.Contains(sb.Status))
                .Select(sb => sb.Id)
                .ToList();
            if (otherBatchIds.Any(_signingQueueExternal.IsSessionAlive))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorOtherBatchSigning);
            }
            if (!SigningBatchConst.SESSION_OPENABLE_STATUSES.Contains(signingBatch.Status))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotSignable);
            }

            var verificationTimeUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var certificate = _certificateValidatorExternal.LoadTrusted(dto.CertificateBase64, verificationTimeUtc);
            CertificateCheckDto check;
            try
            {
                check = await _certificateValidatorExternal.CheckForSigningAsync(certificate, verificationTimeUtc, CancellationToken.None);
            }
            catch
            {
                certificate.Dispose();
                throw;
            }
            var oldData = new { signingBatch.Id, signingBatch.CertificateThumbprint };

            signingBatch.CertificateThumbprint = certificate.Thumbprint;
            signingBatch.CertificateSerialNumber = certificate.SerialNumber;
            signingBatch.CertificateSubject = certificate.Subject;
            signingBatch.CertificateIssuer = certificate.Issuer;
            signingBatch.ModifiedBy = currentUserId;
            signingBatch.ModifiedDate = GetVietnamTime();
            _signingQueueExternal.OpenSession(id, certificate, check.NextCheckAtUtc);
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_OPEN_SESSION, AuditLogConstants.ACTION_TYPE_UPDATE, $"Mở phiên ký lô {signingBatch.SignedFolderName}",
                oldData, new { signingBatch.Id, signingBatch.CertificateThumbprint, certificate.Subject, dto.IsOwnerConfirmed });
            _khoDbContext.SaveChanges();

            return _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
        }

        // Đóng phiên ký của lô
        public void CloseSession(int id)
        {
            _logger.LogInformation($"{nameof(CloseSession)} id={id}");
            FindOwnedSigningBatch(id);
            _signingQueueExternal.CloseSession(id);
        }

        // Bắt đầu / ký tiếp: đưa file lỗi về chờ ký, phiên phải mở đúng chứng thư đã chọn và còn file chờ ký
        public FindSigningBatchByIdDto Start(int id)
        {
            _logger.LogInformation($"{nameof(Start)} id={id}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var signingBatch = FindOwnedSigningBatch(id);
            _signingRunService.EnsureNotRunning(id);
            // Lô hệ thống đang được tác vụ nền thêm tệp: ký lúc này thì runner chốt Xong trước khi đủ tệp
            var refId = id.ToString();
            if (_khoDbContext.BackgroundTasks.Any(t => t.Kind == BackgroundTaskConst.KIND_SYSTEM_SIGNING_PREPARE && t.RefType == BackgroundTaskConst.REF_TYPE_SIGNING_BATCH
                && t.RefId == refId && SystemSigningConst.PREPARE_UNFINISHED_TASK_STATUSES.Contains(t.Status)))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchPreparing);
            }
            if (!SigningBatchConst.SESSION_OPENABLE_STATUSES.Contains(signingBatch.Status))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotSignable);
            }
            if (string.IsNullOrWhiteSpace(signingBatch.CertificateThumbprint))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateRequired);
            }
            var sessionThumbprint = _signingQueueExternal.GetSessionThumbprint(id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen);
            if (!string.Equals(sessionThumbprint, signingBatch.CertificateThumbprint, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningCertificateMismatch);
            }
            var oldData = new { signingBatch.Id, signingBatch.Status, signingBatch.FailedFiles };

            var failedFiles = _khoDbContext.SigningBatchFiles.Where(sbf => sbf.SigningBatchId == id && sbf.Status == SigningBatchFileConst.FAILED).ToList();
            foreach (var file in failedFiles)
            {
                file.Status = SigningBatchFileConst.PENDING;
                file.ErrorMessage = null;
                file.IsSignatureValid = null;
                file.SignatureValidationMessage = null;
                file.ModifiedBy = currentUserId;
                file.ModifiedDate = now;
            }
            var pendingFiles = _khoDbContext.SigningBatchFiles.Count(sbf => sbf.SigningBatchId == id && sbf.Status == SigningBatchFileConst.PENDING) + failedFiles.Count;
            if (pendingFiles == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchEmpty);
            }
            signingBatch.FailedFiles = Math.Max(0, signingBatch.FailedFiles - failedFiles.Count);
            signingBatch.Status = SigningBatchConst.SIGNING;
            signingBatch.StopReason = null;
            signingBatch.FinishedAt = null;
            signingBatch.StartedAt ??= now;
            signingBatch.ModifiedBy = currentUserId;
            signingBatch.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_START, AuditLogConstants.ACTION_TYPE_UPDATE, $"Bắt đầu ký lô {signingBatch.SignedFolderName}",
                oldData, new { signingBatch.Id, signingBatch.Status, RequeuedFiles = failedFiles.Count, PendingFiles = pendingFiles });
            _khoDbContext.SaveChanges();

            _signingRunService.Start(signingBatch);
            return _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
        }

        // Tạm dừng lô đang ký; lô tạm dừng không giữ phiên để người ký mở được lô khác ngay
        public FindSigningBatchByIdDto Pause(int id)
        {
            _logger.LogInformation($"{nameof(Pause)} id={id}");
            var signingBatch = FindOwnedSigningBatch(id);
            if (signingBatch.Status != SigningBatchConst.SIGNING)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotRunning);
            }
            signingBatch.Status = SigningBatchConst.PAUSED;
            signingBatch.StopReason = SigningBatchConst.PAUSED_BY_USER_REASON;
            signingBatch.ModifiedBy = getCurrentUserId();
            signingBatch.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_PAUSE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Tạm dừng lô ký {signingBatch.SignedFolderName}",
                null, new { signingBatch.Id, signingBatch.SignedFiles, signingBatch.FailedFiles });
            _khoDbContext.SaveChanges();

            _signingRunService.Stop(id);
            _signingQueueExternal.CloseSession(id);
            return _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
        }

        // Huỷ lô chưa kết thúc; lô đã huỷ không ký tiếp được nên file nguồn hết tác dụng, file đã ký vẫn giữ để tải
        public async Task<FindSigningBatchByIdDto> Cancel(int id)
        {
            _logger.LogInformation($"{nameof(Cancel)} id={id}");
            var signingBatch = FindOwnedSigningBatch(id);
            if (SigningBatchConst.FINISHED_STATUSES.Contains(signingBatch.Status))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFinished);
            }
            var oldData = new { signingBatch.Id, signingBatch.Status };
            var now = GetVietnamTime();
            signingBatch.Status = SigningBatchConst.CANCELLED;
            signingBatch.FinishedAt = now;
            signingBatch.ModifiedBy = getCurrentUserId();
            signingBatch.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_CANCEL, AuditLogConstants.ACTION_TYPE_UPDATE, $"Hủy lô ký {signingBatch.SignedFolderName}",
                oldData, new { signingBatch.Id, signingBatch.Status, signingBatch.SignedFiles, signingBatch.FailedFiles });
            _khoDbContext.SaveChanges();

            _signingRunService.Stop(id);
            _signingQueueExternal.CloseSession(id);
            await _fileStorageExternal.DeleteByPrefixAsync(BuildSourceObjectKeyPrefix(id));
            return _mapper.Map<FindSigningBatchByIdDto>(signingBatch);
        }

        // Xoá mềm lô cùng file của lô (lô và file chung một lần lưu), rồi dọn file nguồn và file đã ký trên kho file
        public async Task Delete(int id)
        {
            _logger.LogInformation($"{nameof(Delete)} id={id}");
            var signingBatch = FindOwnedSigningBatch(id);
            if (!SigningBatchConst.DELETABLE_STATUSES.Contains(signingBatch.Status))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotDeletable);
            }
            var oldData = new { signingBatch.Id, signingBatch.Status, signingBatch.TotalFiles, signingBatch.SignedFiles };
            signingBatch.Deleted = true;
            foreach (var file in _khoDbContext.SigningBatchFiles.Where(sbf => sbf.SigningBatchId == id).ToList())
            {
                file.Deleted = true;
            }
            AddAuditLog(AuditLogConstants.ACTION_SIGNING_BATCH_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa lô ký {signingBatch.SignedFolderName}", oldData, null);
            _khoDbContext.SaveChanges();

            // Kho file không rollback được nên chỉ dọn sau khi DB đã chốt
            await _fileStorageExternal.DeleteByPrefixAsync(BuildBatchObjectKeyPrefix(id));
        }

        // Tiến độ lô: lô đang chạy lấy số đếm trong runner, không thì đọc DB; chủ lô hoặc Admin xem được
        public SigningBatchProgressDto GetProgress(int id)
        {
            var signingBatch = FindViewableSigningBatch(id);
            return _signingRunService.GetProgress(id) ?? _mapper.Map<SigningBatchProgressDto>(signingBatch);
        }

        // Plugin hỏi dài các yêu cầu ký đang chờ của lô
        public async Task<List<SignatureRequestDto>> TakeRequests(int id, CancellationToken cancellationToken)
        {
            FindOwnedSigningBatch(id);
            return await _signingQueueExternal.TakeRequestsAsync(id, cancellationToken);
        }

        // Plugin gửi chữ ký rồi hỏi tiếp yêu cầu mới trong cùng lượt
        public async Task<List<SignatureRequestDto>> SubmitSignatures(int id, List<SignatureResultDto> results, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(SubmitSignatures)} id={id}, resultCount={results.Count}");
            FindOwnedSigningBatch(id);
            _signingQueueExternal.SubmitSignatures(id, results);
            return await _signingQueueExternal.TakeRequestsAsync(id, cancellationToken);
        }

        // Link tải tạm bản đã ký của một file
        public string GetSignedFileUrl(int id, int fileId)
        {
            _logger.LogInformation($"{nameof(GetSignedFileUrl)} id={id}, fileId={fileId}");
            FindViewableSigningBatch(id);
            var file = _khoDbContext.SigningBatchFiles.AsNoTracking().FirstOrDefault(sbf => sbf.Id == fileId && sbf.SigningBatchId == id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFileNotFound);
            if (file.Status != SigningBatchFileConst.DONE || string.IsNullOrWhiteSpace(file.SignedObjectKey))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSignedFileNotReady);
            }
            return _fileStorageExternal.GetTemporaryUrl(file.SignedObjectKey, file.FileName, TimeSpan.FromMinutes(SigningBatchConst.SIGNED_URL_MINUTES));
        }

        // Đọc PDF nguồn của một file trong lô để người ký xem trước khối chữ ký trước khi mở phiên
        public async Task<ExportFileDto> GetSourceFile(int id, int fileId, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(GetSourceFile)} id={id}, fileId={fileId}");
            FindViewableSigningBatch(id);
            var file = _khoDbContext.SigningBatchFiles.AsNoTracking().FirstOrDefault(sbf => sbf.Id == fileId && sbf.SigningBatchId == id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchFileNotFound);
            var content = await _fileStorageExternal.DownloadAsync(file.SourceObjectKey, cancellationToken);
            return new ExportFileDto { Content = content, ContentType = SigningBatchConst.PDF_CONTENT_TYPE, FileName = file.FileName };
        }

        // Tạo tác vụ nền nén các file đã ký của lô thành một ZIP; jobId là Id tác vụ nền
        public ViewSigningBatchZipJobDto CreateZipJob(int id)
        {
            _logger.LogInformation($"{nameof(CreateZipJob)} id={id}");
            var signingBatch = FindViewableSigningBatch(id);
            if (!_khoDbContext.SigningBatchFiles.Any(sbf => sbf.SigningBatchId == id && sbf.Status == SigningBatchFileConst.DONE && sbf.SignedObjectKey != null))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorZipNoSignedFile);
            }

            var parameters = new SigningBatchZipParametersDto
            {
                SigningBatchId = id,
                FileName = $"{signingBatch.SignedFolderName}{SigningBatchConst.ZIP_EXTENSION}",
                ObjectKey = $"{BuildBatchObjectKeyPrefix(id)}{SigningBatchConst.ZIP_FOLDER}/{Guid.NewGuid():N}{SigningBatchConst.ZIP_EXTENSION}",
            };
            var backgroundTaskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SIGNING_BATCH_ZIP, BackgroundTaskConst.REF_TYPE_SIGNING_BATCH, id.ToString(),
                Guid.NewGuid(), parameters, null);
            return new ViewSigningBatchZipJobDto { JobId = backgroundTaskId.ToString(), Status = SigningBatchConst.ZIP_STATUS_WAITING, FileName = parameters.FileName };
        }

        // Trạng thái tác vụ nén của chính người gọi; xong thì kèm link tải tạm
        public ViewSigningBatchZipJobDto FindZipJob(string jobId)
        {
            _logger.LogInformation($"{nameof(FindZipJob)} jobId={jobId}");
            var currentUserId = getCurrentUserId();
            var backgroundTask = int.TryParse(jobId, out var backgroundTaskId)
                ? _khoDbContext.BackgroundTasks.AsNoTracking().FirstOrDefault(t => t.Id == backgroundTaskId
                    && t.Kind == BackgroundTaskConst.KIND_SIGNING_BATCH_ZIP && t.CreatedByUserId == currentUserId)
                : null;
            if (backgroundTask == null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskNotFound);
            }

            var parameters = JsonSerializer.Deserialize<SigningBatchZipParametersDto>(backgroundTask.ParametersJson)!;
            var status = backgroundTask.Status switch
            {
                BackgroundTaskConst.STATUS_RUNNING => SigningBatchConst.ZIP_STATUS_RUNNING,
                BackgroundTaskConst.STATUS_SUCCEEDED => SigningBatchConst.ZIP_STATUS_SUCCEEDED,
                BackgroundTaskConst.STATUS_FAILED => SigningBatchConst.ZIP_STATUS_FAILED,
                _ => SigningBatchConst.ZIP_STATUS_WAITING,
            };
            return new ViewSigningBatchZipJobDto
            {
                JobId = jobId,
                Status = status,
                FileName = parameters.FileName,
                DownloadUrl = status == SigningBatchConst.ZIP_STATUS_SUCCEEDED
                    ? _fileStorageExternal.GetTemporaryUrl(parameters.ObjectKey, parameters.FileName, TimeSpan.FromMinutes(SigningBatchConst.ZIP_URL_MINUTES))
                    : null,
                ErrorMessage = status == SigningBatchConst.ZIP_STATUS_FAILED ? backgroundTask.ErrorMessage ?? SigningBatchConst.ZIP_FAILED_MESSAGE : null,
            };
        }

        public static string BuildBatchObjectKeyPrefix(int signingBatchId)
        {
            return $"{SigningBatchConst.OBJECT_KEY_PREFIX}/{signingBatchId}/";
        }

        public static string BuildSourceObjectKeyPrefix(int signingBatchId)
        {
            return $"{SigningBatchConst.OBJECT_KEY_PREFIX}/{signingBatchId}/{SigningBatchConst.SOURCE_FOLDER}/";
        }

        // Bản ký đặt theo Id file (duy nhất) thay vì thứ tự: hai đợt tải song song có thể trùng thứ tự
        public static string BuildSignedObjectKey(int signingBatchId, int signingBatchFileId)
        {
            return $"{SigningBatchConst.OBJECT_KEY_PREFIX}/{signingBatchId}/{SigningBatchConst.SIGNED_FOLDER}/{signingBatchFileId}{SigningBatchConst.PDF_EXTENSION}";
        }

        public static string ToErrorMessage(Exception exception)
        {
            var message = exception.Message;
            return message.Length > SigningBatchConst.MAX_ERROR_MESSAGE_LENGTH ? message[..SigningBatchConst.MAX_ERROR_MESSAGE_LENGTH] : message;
        }

        // Mẫu dùng để ký phải còn tồn tại và cho ra khối chữ ký nhìn thấy được: không có thì chữ ký số dựng ra ô ẩn trên trang
        private void EnsureSigningTemplate(int templateId)
        {
            var template = _khoDbContext.Templates.AsNoTracking().FirstOrDefault(t => t.Id == templateId)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotFound);
            var positionKinds = _khoDbContext.TemplatePositions.Where(tp => tp.TemplateId == templateId).Select(tp => tp.Kind).ToList();
            // Ảnh dấu / chữ ký tay chỉ là ô chữ ký khi mẫu đặt chữ ký số vào ảnh
            var hasVisibleSignature = positionKinds.Any(kind => kind switch
            {
                TemplatePositionConst.DIGITAL_SIGNATURE => template.IsShowDigitalSignature,
                TemplatePositionConst.STAMP => template.IsDigitalSignatureInImage && !string.IsNullOrWhiteSpace(template.StampImageObjectKey),
                TemplatePositionConst.WET_SIGNATURE => template.IsDigitalSignatureInImage && !string.IsNullOrWhiteSpace(template.WetSignatureImageObjectKey),
                _ => false,
            });
            if (!hasVisibleSignature)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTemplateNotConfigured);
            }
        }

        // Tên thư mục bản ký bỏ ký tự đường dẫn / điều khiển, không được rỗng
        private static string NormalizeSignedFolderName(string? signedFolderName)
        {
            var normalizedName = new string((signedFolderName ?? String.Empty).Where(c => c != '/' && c != '\\' && !char.IsControl(c)).ToArray()).Trim();
            if (normalizedName.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSignedFolderNameRequired);
            }
            return normalizedName;
        }

        // Lý do bỏ qua file: rỗng, không phải PDF, quá cỡ, trùng tên với file đã có trong lô
        private static string? FindRejectReason(string fileName, long length, long maxLength, HashSet<string> acceptedFileNames)
        {
            if (length <= 0)
            {
                return SigningBatchConst.SKIP_REASON_EMPTY;
            }
            if (!fileName.EndsWith(SigningBatchConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase))
            {
                return SigningBatchConst.SKIP_REASON_NOT_PDF;
            }
            if (length > maxLength)
            {
                return string.Format(SigningBatchConst.SKIP_REASON_TOO_LARGE, maxLength / SigningBatchConst.BYTES_PER_MEGABYTE);
            }
            return acceptedFileNames.Add(fileName) ? null : SigningBatchConst.SKIP_REASON_DUPLICATE;
        }

        // Chỉ đọc và tải: chủ lô hoặc Admin; thao tác ghi vẫn qua FindOwnedSigningBatch
        private SigningBatch FindViewableSigningBatch(int id)
        {
            var signingBatch = _khoDbContext.SigningBatches.FirstOrDefault(sb => sb.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotFound);
            var currentUserId = getCurrentUserId();
            if (signingBatch.CreatedBy != currentUserId && !_permissionService.IsAdmin(currentUserId))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotOwned);
            }
            return signingBatch;
        }

        private SigningBatch FindOwnedSigningBatch(int id)
        {
            var signingBatch = _khoDbContext.SigningBatches.FirstOrDefault(sb => sb.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotFound);
            if (signingBatch.CreatedBy != getCurrentUserId())
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningBatchNotOwned);
            }
            return signingBatch;
        }
    }
}
