using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Base.Interfaces.External.Mail;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Base.Interfaces.External.Usage;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.applications.Module.Usage.Dtos.UsageCopy;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.BackgroundJob;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Implements
{
    // Cấp bản cho dòng phiếu đã duyệt (TT05 Đ37, 40–43): bản đọc theo phiếu, bản sao, bản sao có xác thực (ký qua K02), gói DIP, bản giấy; job xoá sau hạn.
    // Mọi đường phục vụ tệp cho độc giả kiểm hồ sơ còn Đang lưu ngay lúc phục vụ
    public class UsageCopyService : BaseService, IUsageCopyService
    {
        private static readonly string[] StaffPermissions =
            [PermissionConstants.FUNCTION_COPY_ISSUE, PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE,
                PermissionConstants.FUNCTION_INFO_APPROVE];

        private readonly IPermissionService _permissionService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IReadingCopyPdfExternal _readingCopyPdfExternal;
        private readonly IAccessLogService _accessLogService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly ISystemSigningService _systemSigningService;
        private readonly IUsageDipService _usageDipService;
        private readonly INotificationService _notificationService;
        private readonly IMailExternal _mailExternal;
        private readonly AuthServerSettings _authServerSettings;
        private readonly ArchiveSettings _archiveSettings;

        public UsageCopyService(KhoDbContext khoDbContext, IMapper mapper, ILogger<UsageCopyService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService, IBusinessRuleService businessRuleService, IFileStorageExternal fileStorageExternal,
            IReadingCopyPdfExternal readingCopyPdfExternal, IAccessLogService accessLogService, IBackgroundTaskService backgroundTaskService,
            IBackgroundJobExternal backgroundJobExternal, ISystemSigningService systemSigningService, IUsageDipService usageDipService,
            INotificationService notificationService, IMailExternal mailExternal, IOptions<AuthServerSettings> authServerSettings,
            IOptions<ArchiveSettings> archiveSettings)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _businessRuleService = businessRuleService;
            _fileStorageExternal = fileStorageExternal;
            _readingCopyPdfExternal = readingCopyPdfExternal;
            _accessLogService = accessLogService;
            _backgroundTaskService = backgroundTaskService;
            _backgroundJobExternal = backgroundJobExternal;
            _systemSigningService = systemSigningService;
            _usageDipService = usageDipService;
            _notificationService = notificationService;
            _mailExternal = mailExternal;
            _authServerSettings = authServerSettings.Value;
            _archiveSettings = archiveSettings.Value;
        }

        // Bản đọc theo phiếu (Đ37): văn bản thuộc hồ sơ có dòng đọc được duyệt của chính độc giả, còn hạn đọc; kể cả hồ sơ chỉ công bố mục lục /
        // có điều kiện. Đóng tên lưu trữ, trả luồng, không lưu và không URL tạm
        public async Task<UsageCopyFileDto> OpenReadingCopy(int documentId)
        {
            _logger.LogInformation($"{nameof(OpenReadingCopy)} documentId={documentId}");
            var currentUserId = getCurrentUserId();
            var today = GetVietnamTime().Date;
            var document = _khoDbContext.ArchiveDocuments.AsNoTracking().FirstOrDefault(d => d.Id == documentId)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorCopyReadNotAllowed);
            var untils = (from c in _khoDbContext.UsageCopies
                          join r in _khoDbContext.UsageRequests on c.RequestId equals r.Id
                          where r.ReaderUserId == currentUserId && c.Kind == UsageCopyConst.KIND_READING && c.DossierId == document.DossierId
                              && c.Status != UsageCopyConst.STATUS_FAILED
                          select c.DownloadUntil).ToList();
            if (untils.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyReadNotAllowed);
            }
            if (!untils.Any(u => u != null && u.Value.Date >= today))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyReadExpired);
            }
            EnsureServed(document.DossierId);
            var content = _readingCopyPdfExternal.AddArchiveName(await DownloadOriginalAsync(document.ObjectKey), GetArchiveName());
            _accessLogService.Add(AccessLogConst.ACTION_REQUEST_READ, document.DossierId, documentId);
            return new UsageCopyFileDto
            {
                Content = content,
                FileName = String.Format(ArchiveSearchConst.READING_COPY_FILE_NAME_FORMAT, document.DocId),
                ContentType = ArchiveConst.PDF_MIME_TYPE,
            };
        }

        // Bản cấp của một phiếu: viên chức / Lãnh đạo xem mọi phiếu, độc giả chỉ phiếu của mình (không thấy lỗi nội bộ, lô ký)
        public List<GetListUsageCopyDto> FindByRequest(int requestId)
        {
            _logger.LogInformation($"{nameof(FindByRequest)} requestId={requestId}");
            var currentUserId = getCurrentUserId();
            var request = _khoDbContext.UsageRequests.AsNoTracking().FirstOrDefault(r => r.Id == requestId)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
            var isStaff = _permissionService.HasAnyPermission(currentUserId, StaffPermissions);
            if (!isStaff && request.ReaderUserId != currentUserId)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
            }
            var items = (from c in _khoDbContext.UsageCopies
                         join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters() on c.DossierId equals d.Id into dossiers
                         from d in dossiers.DefaultIfEmpty()
                         join doc in _khoDbContext.ArchiveDocuments.IgnoreQueryFilters() on c.DocumentId equals doc.Id into docs
                         from doc in docs.DefaultIfEmpty()
                         join iu in _khoDbContext.Users on c.IssuedBy equals iu.Id into issuers
                         from iu in issuers.DefaultIfEmpty()
                         join su in _khoDbContext.Users on c.SignedBy equals su.Id into signers
                         from su in signers.DefaultIfEmpty()
                         where c.RequestId == requestId && (isStaff || c.Status != UsageCopyConst.STATUS_FAILED)
                         orderby c.RequestItemId, c.Id
                         select new GetListUsageCopyDto
                         {
                             Id = c.Id,
                             RequestItemId = c.RequestItemId,
                             Kind = c.Kind,
                             DossierId = c.DossierId,
                             FileCode = d != null ? d.FileCode : null,
                             DocumentId = c.DocumentId,
                             DocId = doc != null ? doc.DocId : null,
                             Status = c.Status,
                             AuthNo = c.AuthNo,
                             SigningBatchId = c.SigningBatchId,
                             SignedByName = su != null ? su.FullName : null,
                             SignedDate = c.SignedDate,
                             IssuedByName = iu != null ? iu.FullName : null,
                             IssuedDate = c.IssuedDate,
                             DownloadUntil = c.DownloadUntil,
                             PurgeDate = c.PurgeDate,
                             PurgedDate = c.PurgedDate,
                             DownloadCount = c.DownloadCount,
                             ErrorText = c.ErrorText,
                             Note = c.Note,
                         }).ToList();
            var today = GetVietnamTime().Date;
            var readingDossierIds = items.Where(i => i.Kind == UsageCopyConst.KIND_READING).Select(i => i.DossierId!.Value).Distinct().ToList();
            var documents = new Dictionary<int, List<UsageCopyDocumentDto>>();
            if (readingDossierIds.Count > 0)
            {
                var readingDocuments = _khoDbContext.ArchiveDocuments.AsNoTracking().Where(d => readingDossierIds.Contains(d.DossierId))
                    .Select(d => new { d.Id, d.DossierId, d.DocId, d.OrderNo }).ToList();
                var documentIds = readingDocuments.Select(d => d.Id).ToList();
                var subjects = (from v in _khoDbContext.ArchiveDocumentDatas
                                join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                where documentIds.Contains(v.DocumentId) && f.Code == ArchiveConst.ELEMENT_SUBJECT
                                select new { v.DocumentId, v.Value })
                               .AsEnumerable()
                               .GroupBy(v => v.DocumentId)
                               .ToDictionary(g => g.Key, g => g.First().Value);
                documents = readingDocuments.GroupBy(d => d.DossierId).ToDictionary(g => g.Key, g => g.OrderBy(d => d.OrderNo)
                    .Select(d => new UsageCopyDocumentDto { Id = d.Id, DocId = d.DocId, OrderNo = d.OrderNo, Subject = subjects.GetValueOrDefault(d.Id) })
                    .ToList());
            }
            foreach (var item in items)
            {
                item.KindName = UsageCopyConst.KIND_NAMES.GetValueOrDefault(item.Kind, String.Empty);
                item.StatusName = UsageCopyConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
                item.CanOpen = item.Status == UsageCopyConst.STATUS_READY && item.DownloadUntil != null && item.DownloadUntil.Value.Date >= today
                    && (item.Kind == UsageCopyConst.KIND_READING || UsageCopyConst.DOWNLOAD_KINDS.Contains(item.Kind));
                if (item.Kind == UsageCopyConst.KIND_READING)
                {
                    item.Documents = documents.GetValueOrDefault(item.DossierId!.Value) ?? [];
                }
                if (!isStaff)
                {
                    item.ErrorText = null;
                    item.SigningBatchId = null;
                }
            }
            return items;
        }

        // Viên chức bấm Cấp bản sao: dòng sao số không xác thực ra bản sao, có xác thực ra PDF chờ ký; tạo tệp ở tác vụ nền
        public UsageCopyTaskResultDto IssueCopies(IssueUsageCopyDto dto)
        {
            _logger.LogInformation($"{nameof(IssueCopies)} requestId={dto.RequestId}, items={dto.ItemIds.Count}");
            return CreateAndEnqueue(dto, BackgroundTaskConst.KIND_USAGE_COPY_ISSUE, item => item.CopyFormat == UsageRequestConst.COPY_FORMAT_DIGITAL
                ? item.AuthType switch
                {
                    UsageRequestConst.AUTH_NONE => UsageCopyConst.KIND_COPY,
                    UsageRequestConst.AUTH_CERTIFIED => UsageCopyConst.KIND_CERTIFIED,
                    _ => null,
                }
                : null);
        }

        // Bước 1 của gói DIP: cấp số xác thực, tạo tệp văn bản xác thực PDF/A chờ ký
        public UsageCopyTaskResultDto BuildDip(IssueUsageCopyDto dto)
        {
            _logger.LogInformation($"{nameof(BuildDip)} requestId={dto.RequestId}, items={dto.ItemIds.Count}");
            return CreateAndEnqueue(dto, BackgroundTaskConst.KIND_USAGE_DIP_BUILD,
                item => item.CopyFormat == UsageRequestConst.COPY_FORMAT_DIGITAL && item.AuthType == UsageRequestConst.AUTH_DIP ? UsageCopyConst.KIND_DIP : null);
        }

        // Bản Chờ ký mà tệp hoặc lô ký cũ không dùng được: tạo lại tệp, giữ số xác thực. Bỏ SigningBatchId để lô cũ có ký cũng không ghi đè bản mới
        public UsageCopyTaskResultDto ReissueCopies(ReissueUsageCopyDto dto)
        {
            _logger.LogInformation($"{nameof(ReissueCopies)} requestId={dto.RequestId}, copies={dto.CopyIds.Count}");
            var currentUserId = getCurrentUserId();
            EnsureJobServer();
            List<UsageCopy> copies;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(dto.RequestId);
                copies = FindCopies(dto.CopyIds);
                var signingBatchIds = copies.Select(c => c.SigningBatchId).ToList();
                if (copies.Any(c => c.RequestId != dto.RequestId || c.Kind is not (UsageCopyConst.KIND_CERTIFIED or UsageCopyConst.KIND_DIP)
                        || c.Status != UsageCopyConst.STATUS_WAITING_SIGN)
                    || _khoDbContext.SigningBatches.Any(b => signingBatchIds.Contains(b.Id) && b.Status == SigningBatchConst.SIGNING))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotReissuable);
                }
                var now = GetVietnamTime();
                foreach (var copy in copies)
                {
                    copy.Status = UsageCopyConst.STATUS_CREATING;
                    copy.SigningBatchId = null;
                    copy.IssuedBy = currentUserId;
                    copy.IssuedDate = now;
                    copy.ModifiedBy = currentUserId;
                    copy.ModifiedDate = now;
                }
                var requestCode = _khoDbContext.UsageRequests.Where(r => r.Id == dto.RequestId).Select(r => r.Code).First();
                AddAuditLog(UsageCopyConst.ACTION_ISSUE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageCopyConst.AUDIT_REISSUE_FORMAT, copies.Count, requestCode),
                    null, copies.Select(c => new { c.Id, c.AuthNo }));
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            return Enqueue(BackgroundTaskConst.KIND_USAGE_COPY_ISSUE, dto.RequestId, copies.Select(c => c.Id).ToList());
        }

        // Bước 2 của gói DIP, sau khi đã ký tệp xác thực: đóng ZIP ở tác vụ nền
        public UsageCopyTaskResultDto PackageDip(PackageUsageDipDto dto)
        {
            _logger.LogInformation($"{nameof(PackageDip)} copies={dto.CopyIds.Count}");
            var currentUserId = getCurrentUserId();
            var copies = FindCopies(dto.CopyIds);
            // Lỗi ở lần đóng gói trước (đã ký) thì đóng lại được
            if (copies.Any(c => c.Kind != UsageCopyConst.KIND_DIP || c.SignedObjectKey == null
                || c.Status is not (UsageCopyConst.STATUS_WAITING_PACKAGE or UsageCopyConst.STATUS_FAILED)))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotPackable);
            }
            EnsureJobServer();
            var now = GetVietnamTime();
            foreach (var copy in copies)
            {
                copy.Status = UsageCopyConst.STATUS_CREATING;
                copy.ErrorText = null;
                copy.ModifiedBy = currentUserId;
                copy.ModifiedDate = now;
            }
            _khoDbContext.SaveChanges();
            return Enqueue(BackgroundTaskConst.KIND_USAGE_DIP_BUILD, copies[0].RequestId, copies.Select(c => c.Id).ToList());
        }

        // Trình ký bản sao có xác thực / tệp xác thực DIP qua K02; chữ ký số thể hiện bằng chữ "BẢN SAO" của mẫu chữ ký (Đ41.2)
        public async Task<UsageCopySigningBatchResultDto> CreateSigningBatch(CreateUsageCopySigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(CreateSigningBatch)} copies={dto.CopyIds.Count}, templateId={dto.TemplateId}");
            var currentUserId = getCurrentUserId();
            var copies = FindCopies(dto.CopyIds);
            if (copies.Any(c => c.Kind is not (UsageCopyConst.KIND_CERTIFIED or UsageCopyConst.KIND_DIP) || c.Status != UsageCopyConst.STATUS_WAITING_SIGN || c.ObjectKey == null))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotSignable);
            }
            if (copies.Select(c => c.RequestId).Distinct().Count() != 1)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyInvalid);
            }
            // Tệp xác thực DIP là văn bản riêng, Đ41.2 chỉ quy định chữ ký trên bản sao tài liệu
            if (copies.Any(c => c.Kind == UsageCopyConst.KIND_CERTIFIED)
                && !_khoDbContext.Templates.Any(t => t.Id == dto.TemplateId && t.Kind == TemplateConst.KIND_COPY))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyTemplateInvalid);
            }
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                foreach (var copy in copies.Where(c => c.AuthNo == null))
                {
                    AssignAuthNo(copy);
                }
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            var requestCode = _khoDbContext.UsageRequests.Where(r => r.Id == copies[0].RequestId).Select(r => r.Code).First();
            var signingBatchId = await _systemSigningService.CreateBatch(new CreateSystemSigningBatchDto
            {
                TemplateId = dto.TemplateId,
                SignedFolderName = String.Format(UsageCopyConst.SIGNING_FOLDER_FORMAT, requestCode),
                Sources = copies.Select(c => new SystemSigningSourceDto
                {
                    RefType = SystemSigningConst.REF_TYPE_USAGE_COPY,
                    RefId = c.Id,
                    FileName = String.Format(UsageCopyConst.CERTIFIED_FILE_NAME_FORMAT, c.AuthNo),
                    SourceObjectKey = c.ObjectKey!,
                }).ToList(),
            });
            var now = GetVietnamTime();
            foreach (var copy in copies)
            {
                copy.SigningBatchId = signingBatchId;
                copy.ModifiedBy = currentUserId;
                copy.ModifiedDate = now;
            }
            AddAuditLog(UsageCopyConst.ACTION_ISSUE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageCopyConst.AUDIT_SIGNING_FORMAT, copies.Count, signingBatchId),
                null, copies.Select(c => new { c.Id, c.AuthNo }));
            _khoDbContext.SaveChanges();
            return new UsageCopySigningBatchResultDto { SigningBatchId = signingBatchId };
        }

        // Bản giấy in và đóng dấu ngoài hệ thống (Đ43, TT06 Đ24.2b); hệ thống chỉ ghi người / ngày / ghi chú
        public void MarkPaperIssued(MarkPaperIssuedDto dto)
        {
            _logger.LogInformation($"{nameof(MarkPaperIssued)} requestId={dto.RequestId}, items={dto.ItemIds.Count}");
            var note = String.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            if (note?.Length > UsageCopyConst.NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyInvalid);
            }
            var currentUserId = getCurrentUserId();
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(dto.RequestId);
                var (request, items) = PrepareItems(dto, item => item.CopyFormat == UsageRequestConst.COPY_FORMAT_PAPER ? UsageCopyConst.KIND_PAPER : null);
                var now = GetVietnamTime();
                foreach (var (item, kind, failed) in items)
                {
                    var copy = failed ?? NewCopy(item, kind, currentUserId, now);
                    copy.Status = UsageCopyConst.STATUS_READY;
                    copy.Note = note;
                }
                AddAuditLog(UsageCopyConst.ACTION_ISSUE, AuditLogConstants.ACTION_TYPE_CREATE, String.Format(UsageCopyConst.AUDIT_PAPER_FORMAT, items.Count, request.Code),
                    null, new { dto.ItemIds, Note = note });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
        }

        // Độc giả tải bản sao / bản xác thực / DIP của phiếu mình tới hạn tải
        public async Task<UsageCopyFileDto> Download(int id)
        {
            _logger.LogInformation($"{nameof(Download)} id={id}");
            var currentUserId = getCurrentUserId();
            var copy = (from c in _khoDbContext.UsageCopies.AsNoTracking()
                        join r in _khoDbContext.UsageRequests on c.RequestId equals r.Id
                        where c.Id == id && r.ReaderUserId == currentUserId && UsageCopyConst.DOWNLOAD_KINDS.Contains(c.Kind)
                        select c).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotFound);
            var today = GetVietnamTime().Date;
            if (copy.Status is UsageCopyConst.STATUS_EXPIRED or UsageCopyConst.STATUS_PURGED || (copy.Status == UsageCopyConst.STATUS_READY && copy.DownloadUntil?.Date < today))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyDownloadExpired);
            }
            if (copy.Status != UsageCopyConst.STATUS_READY)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotReady);
            }
            // Kết quả cung cấp thông tin là tệp viên chức lập, không gắn hồ sơ nên không kiểm hồ sơ Đang lưu
            if (copy.DossierId != null)
            {
                EnsureServed(copy.DossierId.Value);
            }
            var (objectKey, fileName, contentType) = copy.Kind switch
            {
                UsageCopyConst.KIND_INFO_RESULT => (copy.SignedObjectKey ?? copy.ObjectKey!, String.Format(UsageCopyConst.INFO_RESULT_FILE_NAME_FORMAT,
                    _khoDbContext.UsageRequests.Where(r => r.Id == copy.RequestId).Select(r => r.Code).First()), UsageCopyConst.PDF_CONTENT_TYPE),
                UsageCopyConst.KIND_COPY => (copy.ObjectKey!, String.Format(UsageCopyConst.COPY_FILE_NAME_FORMAT,
                    _khoDbContext.ArchiveDocuments.IgnoreQueryFilters().Where(d => d.Id == copy.DocumentId).Select(d => d.DocId).First()), UsageCopyConst.PDF_CONTENT_TYPE),
                UsageCopyConst.KIND_CERTIFIED => (copy.SignedObjectKey!, String.Format(UsageCopyConst.CERTIFIED_FILE_NAME_FORMAT, copy.AuthNo), UsageCopyConst.PDF_CONTENT_TYPE),
                _ => (copy.PackageObjectKey!, String.Format(UsageCopyConst.DIP_FILE_NAME_FORMAT, copy.AuthNo), UsageCopyConst.ZIP_CONTENT_TYPE),
            };
            var content = await _fileStorageExternal.DownloadAsync(objectKey);
            _khoDbContext.UsageCopies.Where(c => c.Id == id).ExecuteUpdate(u => u.SetProperty(c => c.DownloadCount, c => c.DownloadCount + 1));
            return new UsageCopyFileDto { Content = content, FileName = fileName, ContentType = contentType };
        }

        // Tác vụ nền: tạo tệp cho từng bản đang tạo; mỗi bản lưu riêng để một bản lỗi không kéo cả lô
        public async Task ExecuteTask(UsageCopyTaskParametersDto parameters, string userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ExecuteTask)} requestId={parameters.RequestId}, copies={parameters.CopyIds.Count}");
            var request = _khoDbContext.UsageRequests.AsNoTracking().First(r => r.Id == parameters.RequestId);
            var ready = new List<UsageCopy>();
            var done = 0;
            foreach (var copyId in parameters.CopyIds)
            {
                var copy = _khoDbContext.UsageCopies.FirstOrDefault(c => c.Id == copyId && c.Status == UsageCopyConst.STATUS_CREATING);
                if (copy != null)
                {
                    try
                    {
                        var item = _khoDbContext.UsageRequestItems.AsNoTracking().First(i => i.Id == copy.RequestItemId);
                        EnsureServed(copy.DossierId!.Value);
                        if (copy.Kind == UsageCopyConst.KIND_DIP && copy.SignedObjectKey == null)
                        {
                            // Số xác thực và thời hạn sử dụng là hai thông tin của tệp xác thực, phải có trước khi tạo tệp
                            SetDeadlines(copy, item);
                            using (var transaction = _khoDbContext.Database.BeginTransaction())
                            {
                                if (copy.AuthNo == null)
                                {
                                    AssignAuthNo(copy);
                                }
                                _khoDbContext.SaveChanges();
                                transaction.Commit();
                            }
                            var authKey = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.AUTH_OBJECT_KEY_FORMAT, copy.Id);
                            await UploadAsync(_usageDipService.BuildAuthenticationPdf(copy), authKey, UsageCopyConst.PDF_CONTENT_TYPE);
                            copy.ObjectKey = authKey;
                            copy.Status = UsageCopyConst.STATUS_WAITING_SIGN;
                        }
                        else if (copy.Kind == UsageCopyConst.KIND_DIP)
                        {
                            copy.PackageObjectKey = await _usageDipService.Build(copy, userId, () => progress.ReportAsync(done * 100 / parameters.CopyIds.Count,
                                String.Format(UsageCopyConst.ISSUE_PROGRESS_FORMAT, done, parameters.CopyIds.Count)));
                            copy.Status = UsageCopyConst.STATUS_READY;
                        }
                        else
                        {
                            var document = _khoDbContext.ArchiveDocuments.AsNoTracking().First(d => d.Id == copy.DocumentId);
                            var pdf = await DownloadOriginalAsync(document.ObjectKey);
                            if (item.FromPage != null && item.ToPage != null)
                            {
                                pdf = _readingCopyPdfExternal.ExtractPages(pdf, item.FromPage.Value, item.ToPage.Value);
                            }
                            pdf = _readingCopyPdfExternal.AddArchiveName(pdf, GetArchiveName());
                            // Bản có xác thực không đóng chữ: chữ ký số thể hiện bằng chính chữ "BẢN SAO" (Đ41.2)
                            if (copy.Kind == UsageCopyConst.KIND_COPY)
                            {
                                pdf = _readingCopyPdfExternal.AddCopyMark(pdf);
                            }
                            var key = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.COPY_OBJECT_KEY_FORMAT, copy.Id);
                            await UploadAsync(pdf, key, UsageCopyConst.PDF_CONTENT_TYPE);
                            copy.ObjectKey = key;
                            if (copy.Kind == UsageCopyConst.KIND_COPY)
                            {
                                SetDeadlines(copy, item);
                                copy.Status = UsageCopyConst.STATUS_READY;
                            }
                            else
                            {
                                copy.Status = UsageCopyConst.STATUS_WAITING_SIGN;
                            }
                        }
                        if (copy.Status == UsageCopyConst.STATUS_READY)
                        {
                            ready.Add(copy);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"{nameof(ExecuteTask)} copyId={copyId}");
                        _khoDbContext.ChangeTracker.Clear();
                        copy = _khoDbContext.UsageCopies.First(c => c.Id == copyId);
                        copy.Status = UsageCopyConst.STATUS_FAILED;
                        copy.ErrorText = ex is UserFriendlyException ? ex.Message : UsageCopyConst.BUILD_FAILED_MESSAGE;
                    }
                    copy.ModifiedBy = userId;
                    copy.ModifiedDate = GetVietnamTime();
                    _khoDbContext.SaveChanges();
                }
                done++;
                await progress.ReportAsync(done * 100 / parameters.CopyIds.Count, String.Format(UsageCopyConst.ISSUE_PROGRESS_FORMAT, done, parameters.CopyIds.Count));
            }
            await NotifyCopiesReady(request, ready, userId);
        }

        // Tác vụ đã chốt (kể cả watchdog chốt Lỗi) mà bản còn Đang tạo thì chốt Lỗi để viên chức cấp lại
        public void FailInterrupted(UsageCopyTaskParametersDto parameters, string errorText)
        {
            _logger.LogInformation($"{nameof(FailInterrupted)} requestId={parameters.RequestId}");
            var now = GetVietnamTime();
            var text = errorText.Length > UsageCopyConst.ERROR_TEXT_MAX_LENGTH ? errorText[..UsageCopyConst.ERROR_TEXT_MAX_LENGTH] : errorText;
            _khoDbContext.UsageCopies
                .Where(c => parameters.CopyIds.Contains(c.Id) && c.Status == UsageCopyConst.STATUS_CREATING)
                .ExecuteUpdate(u => u
                    .SetProperty(c => c.Status, UsageCopyConst.STATUS_FAILED)
                    .SetProperty(c => c.ErrorText, text)
                    .SetProperty(c => c.ModifiedBy, AuditLogConstants.SYSTEM_USER)
                    .SetProperty(c => c.ModifiedDate, now));
        }

        // Job hằng ngày: quá hạn tải / hạn đọc thì Hết hạn; tới PurgeDate thì xoá tệp, ghi PurgedDate (Đ37.5, 40.5). Bản đọc không có tệp, chỉ ghi mốc
        public async Task PurgeExpired()
        {
            var now = GetVietnamTime();
            var today = now.Date;
            var expired = _khoDbContext.UsageCopies
                .Where(c => c.Status == UsageCopyConst.STATUS_READY && c.DownloadUntil != null && c.DownloadUntil < today)
                .ExecuteUpdate(u => u
                    .SetProperty(c => c.Status, UsageCopyConst.STATUS_EXPIRED)
                    .SetProperty(c => c.ModifiedBy, AuditLogConstants.SYSTEM_USER)
                    .SetProperty(c => c.ModifiedDate, now));
            var copies = _khoDbContext.UsageCopies
                .Where(c => c.Status == UsageCopyConst.STATUS_EXPIRED && c.PurgeDate != null && c.PurgeDate <= today && c.PurgedDate == null)
                .ToList();
            var purged = 0;
            foreach (var copy in copies)
            {
                try
                {
                    foreach (var key in new[] { copy.ObjectKey, copy.SignedObjectKey, copy.PackageObjectKey }.Where(k => k != null))
                    {
                        await _fileStorageExternal.DeleteAsync(key!);
                    }
                }
                catch (Exception ex)
                {
                    // Để lại Hết hạn, hôm sau job xoá lại
                    _logger.LogError(ex, $"{nameof(PurgeExpired)} copyId={copy.Id}");
                    continue;
                }
                copy.Status = UsageCopyConst.STATUS_PURGED;
                copy.PurgedDate = copy.Kind == UsageCopyConst.KIND_READING ? copy.PurgeDate : now;
                copy.ModifiedBy = AuditLogConstants.SYSTEM_USER;
                copy.ModifiedDate = now;
                _khoDbContext.SaveChanges();
                purged++;
            }
            _logger.LogInformation($"{nameof(PurgeExpired)} expired={expired}, purged={purged}");
        }

        // Gọi trong ApproveBatch trước SaveChanges: dòng đọc được duyệt có bản đọc; hạn đọc của phiếu đặt lại thì mọi bản đọc chưa xoá của phiếu theo hạn mới
        public void SyncReadingCopies(UsageRequest request, IReadOnlyCollection<UsageRequestItem> grantedItems, string issuedBy, DateTime now)
        {
            if (request.ReadUntil == null)
            {
                return;
            }
            var purgeDate = request.ReadUntil.Value.AddDays(GetRule(BusinessRuleConst.CODE_READING_COPY_PURGE));
            var existing = _khoDbContext.UsageCopies.Where(c => c.RequestId == request.Id && c.Kind == UsageCopyConst.KIND_READING && c.PurgedDate == null).ToList();
            foreach (var item in grantedItems.Where(i => existing.All(c => c.RequestItemId != i.Id)))
            {
                existing.Add(NewCopy(item, UsageCopyConst.KIND_READING, issuedBy, now));
            }
            foreach (var copy in existing)
            {
                copy.Status = UsageCopyConst.STATUS_READY;
                copy.DownloadUntil = request.ReadUntil;
                copy.PurgeDate = purgeDate;
                copy.ModifiedBy = issuedBy;
                copy.ModifiedDate = now;
            }
        }

        // Báo độc giả có bản cấp sẵn sàng: chuông, và thư kèm link trang Phiếu của tôi khi phiếu chọn nhận qua thư điện tử (TT05 Đ40.5).
        // Thư không đính tệp và link không tải thẳng được, độc giả phải đăng nhập
        public async Task NotifyCopiesReady(UsageRequest request, IReadOnlyCollection<UsageCopy> copies, string? actorUserId)
        {
            if (copies.Count == 0)
            {
                return;
            }
            var kinds = String.Join(UsageRequestConst.ERROR_SEPARATOR, copies.Select(c => UsageCopyConst.KIND_NAMES[c.Kind]).Distinct());
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_USAGE_COPY_READY,
                RefType = UsageRequestConst.REF_TYPE_USAGE_REQUEST,
                RefId = request.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = [request.ReaderUserId],
                ActorUserId = actorUserId,
                ExcludeActor = true,
                SubjectName = request.Code,
                ErrorMessage = kinds,
            });
            var readerEmail = _khoDbContext.Users.Where(u => u.Id == request.ReaderUserId).Select(u => u.Email).FirstOrDefault();
            if (request.DeliveryMethod != UsageRequestConst.DELIVERY_EMAIL || String.IsNullOrWhiteSpace(readerEmail))
            {
                return;
            }
            var link = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.MY_REQUEST_PATH_FORMAT, _authServerSettings.AppUrl.TrimEnd('/'), request.Id);
            var until = copies.Min(c => c.DownloadUntil)?.ToString(UsageCopyConst.AUTH_DATE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty;
            try
            {
                await _mailExternal.SendAsync(readerEmail, String.Format(UsageCopyConst.MAIL_SUBJECT_FORMAT, request.Code),
                    String.Format(UsageCopyConst.MAIL_BODY_FORMAT, request.Code, link, until));
            }
            catch (Exception ex)
            {
                // Bản đã sẵn sàng và có chuông; thư lỗi không làm hỏng việc cấp
                _logger.LogError(ex, $"{nameof(NotifyCopiesReady)} requestId={request.Id}");
            }
        }

        private UsageCopyTaskResultDto CreateAndEnqueue(IssueUsageCopyDto dto, string taskKind, Func<UsageRequestItem, int?> kindOf)
        {
            var currentUserId = getCurrentUserId();
            EnsureJobServer();
            List<int> copyIds;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(dto.RequestId);
                var (request, items) = PrepareItems(dto, kindOf);
                var now = GetVietnamTime();
                var copies = items.Select(x =>
                {
                    var copy = x.Failed ?? NewCopy(x.Item, x.Kind, currentUserId, now);
                    copy.Status = UsageCopyConst.STATUS_CREATING;
                    return copy;
                }).ToList();
                _khoDbContext.SaveChanges();
                AddAuditLog(UsageCopyConst.ACTION_ISSUE, AuditLogConstants.ACTION_TYPE_CREATE,
                    String.Format(UsageCopyConst.AUDIT_ISSUE_FORMAT, String.Join(UsageRequestConst.ERROR_SEPARATOR, copies.Select(c => UsageCopyConst.KIND_NAMES[c.Kind]).Distinct()),
                        copies.Count, request.Code),
                    null, copies.Select(c => new { c.Id, c.RequestItemId, c.Kind }));
                _khoDbContext.SaveChanges();
                transaction.Commit();
                copyIds = copies.Select(c => c.Id).ToList();
            }
            return Enqueue(taskKind, dto.RequestId, copyIds);
        }

        private UsageCopyTaskResultDto Enqueue(string taskKind, int requestId, List<int> copyIds)
        {
            var parameters = new UsageCopyTaskParametersDto { RequestId = requestId, CopyIds = copyIds };
            try
            {
                var taskId = _backgroundTaskService.Enqueue(taskKind, UsageRequestConst.REF_TYPE_USAGE_REQUEST, requestId.ToString(CultureInfo.InvariantCulture), Guid.NewGuid(),
                    parameters, null);
                return new UsageCopyTaskResultDto { BackgroundTaskId = taskId };
            }
            catch (Exception ex)
            {
                // Bản đã lưu Đang tạo mà không có tác vụ chạy thì chốt Lỗi, cấp lại được
                _logger.LogError(ex, $"{nameof(Enqueue)} requestId={requestId}");
                FailInterrupted(parameters, ex is UserFriendlyException ? ex.Message : UsageCopyConst.BUILD_FAILED_MESSAGE);
                throw;
            }
        }

        // Kiểm các dòng xin cấp: thuộc phiếu sao, đã duyệt và được cấp, đúng hình thức của loại bản, chưa có bản (bản Lỗi thì dùng lại), hồ sơ còn Đang lưu
        private (UsageRequest Request, List<(UsageRequestItem Item, int Kind, UsageCopy? Failed)> Items) PrepareItems(IssueUsageCopyDto dto, Func<UsageRequestItem, int?> kindOf)
        {
            var ids = dto.ItemIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNoItems);
            }
            var request = _khoDbContext.UsageRequests.AsNoTracking().FirstOrDefault(r => r.Id == dto.RequestId)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
            var items = _khoDbContext.UsageRequestItems.AsNoTracking().Where(i => i.RequestId == request.Id && ids.Contains(i.Id)).ToList();
            if (request.Kind != UsageRequestConst.KIND_COPY || items.Count != ids.Count
                || items.Any(i => i.ApprovedDate == null || !UsageRequestConst.ITEM_GRANTED_STATUSES.Contains(i.Status) || kindOf(i) == null))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyItemInvalid);
            }
            var copies = _khoDbContext.UsageCopies.Where(c => c.RequestItemId != null && ids.Contains(c.RequestItemId.Value)).ToList();
            if (copies.Any(c => UsageCopyConst.ACTIVE_STATUSES.Contains(c.Status)))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyAlreadyIssued);
            }
            foreach (var dossierId in items.Select(i => i.DossierId).Distinct())
            {
                EnsureServed(dossierId);
            }
            var result = items.Select(i =>
            {
                var failed = copies.Where(c => c.RequestItemId == i.Id && c.Status == UsageCopyConst.STATUS_FAILED).OrderByDescending(c => c.Id).FirstOrDefault();
                if (failed != null)
                {
                    failed.ErrorText = null;
                    failed.IssuedBy = getCurrentUserId();
                    failed.IssuedDate = GetVietnamTime();
                }
                return (i, kindOf(i)!.Value, failed);
            }).ToList();
            return (request, result);
        }

        private UsageCopy NewCopy(UsageRequestItem item, int kind, string issuedBy, DateTime now)
        {
            var copy = new UsageCopy
            {
                RequestId = item.RequestId,
                RequestItemId = item.Id,
                Kind = kind,
                DossierId = item.DossierId,
                DocumentId = item.DocumentId,
                IssuedBy = issuedBy,
                IssuedDate = now,
                CreatedBy = issuedBy,
                CreatedDate = now,
            };
            _khoDbContext.UsageCopies.Add(copy);
            return copy;
        }

        // Hạn tải = ngày duyệt dòng + COPY_DOWNLOAD_DURATION (Đ40.5), xoá sau READING_COPY_PURGE ngày hết hạn
        private void SetDeadlines(UsageCopy copy, UsageRequestItem item)
        {
            copy.DownloadUntil = item.ApprovedDate!.Value.Date.AddDays(GetRule(BusinessRuleConst.CODE_COPY_DOWNLOAD_DURATION));
            copy.PurgeDate = copy.DownloadUntil.Value.AddDays(GetRule(BusinessRuleConst.CODE_READING_COPY_PURGE));
        }

        // Số xác thực XT-năm-số dùng chung cho bản sao có xác thực và gói DIP; gọi trong transaction để khoá giữ tới lúc lưu
        private void AssignAuthNo(UsageCopy copy)
        {
            _khoDbContext.Database.ExecuteSqlRaw(UsageCopyConst.AUTH_NO_LOCK_SQL);
            var year = GetVietnamTime().Year;
            var prefix = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.AUTH_NO_PREFIX_FORMAT, year);
            var number = _khoDbContext.UsageCopies.IgnoreQueryFilters().Count(c => c.AuthNo != null && c.AuthNo.StartsWith(prefix)) + 1;
            copy.AuthNo = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.AUTH_NO_FORMAT, year, number);
            _khoDbContext.SaveChanges();
        }

        private List<UsageCopy> FindCopies(List<int> copyIds)
        {
            var ids = copyIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNoItems);
            }
            var copies = _khoDbContext.UsageCopies.Where(c => ids.Contains(c.Id)).ToList();
            if (copies.Count != ids.Count)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotFound);
            }
            return copies;
        }

        // H1: hồ sơ bị huỷ / đổi trạng thái thì mọi bản cấp của nó ngừng phục vụ ngay
        private void EnsureServed(int dossierId)
        {
            if (!_khoDbContext.ArchiveDossiers.Any(d => d.Id == dossierId && d.Status == ArchiveConst.STATUS_ACTIVE))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyNotServed);
            }
        }

        private void EnsureJobServer()
        {
            // Kiểm trước khi lưu để không có server thì bản không bị treo Đang tạo
            if (!_backgroundJobExternal.HasServerForQueue(BackgroundJobConst.QUEUE_DEFAULT))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }
        }

        private void LockRequest(int requestId)
        {
            _khoDbContext.Database.ExecuteSqlRaw(UsageRequestConst.REQUEST_LOCK_SQL,
                String.Format(CultureInfo.InvariantCulture, UsageRequestConst.REQUEST_LOCK_RESOURCE_FORMAT, requestId));
        }

        // Bản cấp thiếu tên cơ quan lưu trữ là trái Đ37.3 nên không tạo
        private string GetArchiveName()
        {
            if (String.IsNullOrWhiteSpace(_archiveSettings.Name))
            {
                _logger.LogError($"{nameof(GetArchiveName)} {UsageCopyConst.ARCHIVE_INFO_MISSING_LOG}");
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyFailed);
            }
            return _archiveSettings.Name.Trim();
        }

        private async Task<byte[]> DownloadOriginalAsync(string objectKey)
        {
            try
            {
                return await _fileStorageExternal.DownloadAsync(objectKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(DownloadOriginalAsync)} objectKey={objectKey}");
                throw new UserFriendlyException(ErrorCodes.UsageErrorCopyFailed);
            }
        }

        private async Task UploadAsync(byte[] content, string objectKey, string contentType)
        {
            await using (var stream = new MemoryStream(content))
            {
                await _fileStorageExternal.UploadPrivateAsync(stream, objectKey, contentType);
            }
        }

        private int GetRule(string code)
        {
            return (int)(_businessRuleService.GetValue(code) ?? 0);
        }
    }
}
