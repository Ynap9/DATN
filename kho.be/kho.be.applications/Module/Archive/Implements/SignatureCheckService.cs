using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.SignatureCheck;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class SignatureCheckService : BaseService, ISignatureCheckService
    {
        // Lưu kết quả theo từng nhóm văn bản để lượt dài không giữ hàng chục nghìn dòng trong bộ nhớ
        private const int SAVE_BATCH_DOCUMENTS = 50;

        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ISignatureValidatorExternal _signatureValidatorExternal;
        private readonly IArchiveTimestampExternal _archiveTimestampExternal;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly INotificationService _notificationService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IPermissionService _permissionService;

        public SignatureCheckService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SignatureCheckService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IFileStorageExternal fileStorageExternal, ISignatureValidatorExternal signatureValidatorExternal,
            IArchiveTimestampExternal archiveTimestampExternal, IPreservationEventService preservationEventService, IBackgroundTaskService backgroundTaskService, INotificationService notificationService,
            IBusinessRuleService businessRuleService, IPermissionService permissionService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _signatureValidatorExternal = signatureValidatorExternal;
            _archiveTimestampExternal = archiveTimestampExternal;
            _preservationEventService = preservationEventService;
            _backgroundTaskService = backgroundTaskService;
            _notificationService = notificationService;
            _businessRuleService = businessRuleService;
            _permissionService = permissionService;
        }

        // "Kiểm ngay": tạo lượt kiểm = một tác vụ nền; mỗi lúc chỉ một lượt (khoá độc quyền)
        public int StartCheck(StartSignatureCheckDto dto)
        {
            _logger.LogInformation($"{nameof(StartCheck)} dto={JsonSerializer.Serialize(dto)}");
            // Bấm lại cùng RequestId (lỗi mạng) trả lượt cũ, không ghi AuditLog lần nữa
            var currentUserId = getCurrentUserId();
            var existingTaskId = _khoDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_SIGNATURE_CHECK)
                .Select(t => (int?)t.Id)
                .FirstOrDefault();
            if (existingTaskId != null)
            {
                return existingTaskId.Value;
            }
            var taskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SIGNATURE_CHECK, SignatureCheckConst.REF_TYPE_CHECK,
                SignatureCheckConst.REF_ID_ALL, dto.RequestId, new SignatureCheckTaskParametersDto(), SignatureCheckConst.EXCLUSIVE_KEY);
            AddAuditLog(AuditLogConstants.ACTION_SIGNATURE_CHECK, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(SignatureCheckConst.AUDIT_START_FORMAT, taskId), null, new { BackgroundTaskId = taskId });
            _khoDbContext.SaveChanges();
            return taskId;
        }

        // Job tháng: tạo lượt dưới tên "system"; đang có lượt chạy thì bỏ qua kỳ này
        public void StartScheduled()
        {
            _logger.LogInformation(nameof(StartScheduled));
            try
            {
                var taskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SIGNATURE_CHECK, SignatureCheckConst.REF_TYPE_CHECK,
                    SignatureCheckConst.REF_ID_ALL, Guid.NewGuid(), new SignatureCheckTaskParametersDto(), SignatureCheckConst.EXCLUSIVE_KEY,
                    AuditLogConstants.SYSTEM_USER);
                _logger.LogInformation($"{nameof(StartScheduled)} taskId={taskId}");
            }
            catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.CoreErrorBackgroundTaskRunning)
            {
                _logger.LogWarning($"{nameof(StartScheduled)}: đang có lượt kiểm chữ ký chạy, bỏ qua kỳ này");
            }
        }

        // Kiểm lần lượt văn bản PDF của hồ sơ Đang lưu (online để hỏi OCSP); lỗi một tệp ghi vào dòng của tệp đó rồi đi tiếp
        public async Task<SignatureCheckResultDto> RunFromTask(int backgroundTaskId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(RunFromTask)} backgroundTaskId={backgroundTaskId}");
            // Lần thử lại của tác vụ kiểm lại từ đầu, bỏ kết quả dở của lần trước
            _khoDbContext.SignatureCheckItems.Where(i => i.BackgroundTaskId == backgroundTaskId).ExecuteDelete();
            var warningDays = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_SIGNATURE_EXPIRY_WARNING) ?? 0);
            var documents = (from x in _khoDbContext.ArchiveDocuments.AsNoTracking()
                             join d in _khoDbContext.ArchiveDossiers.AsNoTracking() on x.DossierId equals d.Id
                             where d.Status == ArchiveConst.STATUS_ACTIVE && x.ObjectKey.EndsWith(ArchiveConst.PDF_EXTENSION)
                             orderby x.Id
                             select new { x.Id, x.DossierId, x.ObjectKey }).ToList();
            await progress.ReportAsync(0, String.Format(SignatureCheckConst.PROGRESS_FORMAT, 0, documents.Count));
            var destroyedCount = 0;
            for (var index = 0; index < documents.Count; index++)
            {
                var document = documents[index];
                var checkedDate = GetVietnamTime();
                List<SignatureReportDto>? reports = null;
                string? readError = null;
                try
                {
                    var pdf = await _fileStorageExternal.DownloadAsync(document.ObjectKey);
                    reports = await _signatureValidatorExternal.ValidateAsync(pdf, true, false, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"{nameof(RunFromTask)} documentId={document.Id}");
                    readError = ex.Message;
                }
                // Danh sách lấy từ đầu lượt: tài liệu / hồ sơ bị huỷ trong lúc lượt đang chạy đã xoá tệp, không phải tệp lỗi
                var isDestroyed = readError != null && !_khoDbContext.ArchiveDocuments.Any(x => x.Id == document.Id
                    && _khoDbContext.ArchiveDossiers.Any(d => d.Id == x.DossierId && d.Status != ArchiveConst.STATUS_DESTROYED));
                var items = new List<SignatureCheckItem>();
                if (isDestroyed)
                {
                    destroyedCount++;
                }
                else if (readError != null)
                {
                    items.Add(new SignatureCheckItem
                    {
                        Status = SignatureCheckConst.STATUS_ERROR,
                        Message = Cut(String.Format(SignatureCheckConst.MESSAGE_READ_ERROR_FORMAT, readError), SignatureCheckConst.MESSAGE_MAX_LENGTH),
                        CheckedDate = checkedDate,
                    });
                }
                else if (reports == null || reports.Count == 0)
                {
                    items.Add(new SignatureCheckItem
                    {
                        Status = SignatureCheckConst.STATUS_NO_SIGNATURE,
                        Message = SignatureCheckConst.MESSAGE_NO_SIGNATURE,
                        CheckedDate = checkedDate,
                    });
                }
                else
                {
                    var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
                    foreach (var report in reports)
                    {
                        var (status, message) = Classify(report, warningDays, nowUtc);
                        items.Add(new SignatureCheckItem
                        {
                            SignatureIndex = report.Index,
                            SignerName = Cut(report.SignerName, SignatureCheckConst.SIGNER_MAX_LENGTH),
                            SerialNumber = Cut(report.SerialNumber, SignatureCheckConst.SERIAL_MAX_LENGTH),
                            Issuer = Cut(report.Issuer, SignatureCheckConst.ISSUER_MAX_LENGTH),
                            CertificateNotAfterUtc = report.CertificateNotAfterUtc,
                            Status = status,
                            Message = Cut(message, SignatureCheckConst.MESSAGE_MAX_LENGTH),
                            CheckedDate = checkedDate,
                        });
                    }
                }
                foreach (var item in items)
                {
                    item.BackgroundTaskId = backgroundTaskId;
                    item.DossierId = document.DossierId;
                    item.DocumentId = document.Id;
                    _khoDbContext.SignatureCheckItems.Add(item);
                }
                if ((index + 1) % SAVE_BATCH_DOCUMENTS == 0 || index == documents.Count - 1)
                {
                    _khoDbContext.SaveChanges();
                    _khoDbContext.ChangeTracker.Clear();
                }
                await progress.ReportAsync((index + 1) * BackgroundTaskConst.PROGRESS_DONE / documents.Count,
                    String.Format(SignatureCheckConst.PROGRESS_FORMAT, index + 1, documents.Count));
            }

            var result = new SignatureCheckResultDto { DocumentCount = documents.Count - destroyedCount, Counts = CountByStatus(backgroundTaskId) };
            var warnings = result.Counts.Where(c => SignatureCheckConst.WARNING_STATUSES.Contains(c.Status) && c.Count > 0).ToList();
            if (warnings.Count > 0)
            {
                var subject = String.Format(SignatureCheckConst.NOTIFY_SUBJECT_FORMAT, backgroundTaskId);
                var counts = String.Join(SignatureCheckConst.MESSAGE_JOINER,
                    warnings.Select(w => String.Format(SignatureCheckConst.NOTIFY_COUNT_FORMAT, w.StatusName, w.Count)));
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_SIGNATURE_CHECK_WARNING,
                    RefType = SignatureCheckConst.REF_TYPE_CHECK,
                    RefId = backgroundTaskId.ToString(CultureInfo.InvariantCulture),
                    BackgroundTaskId = backgroundTaskId,
                    UserIds = _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_SIGNATURE_CHECK_UPDATE),
                    IncludeAdmins = true,
                    Body = String.Format(SignatureCheckConst.NOTIFY_BODY_FORMAT, subject, counts),
                });
            }
            return result;
        }

        // Lượt kiểm gần nhất, kể cả đang chạy / lỗi, hoặc chỉ lượt đã xong; không có thì null
        public ViewSignatureCheckRunDto? FindLatestRun(bool succeededOnly)
        {
            _logger.LogInformation($"{nameof(FindLatestRun)} succeededOnly={succeededOnly}");
            var taskId = _khoDbContext.BackgroundTasks
                .Where(t => t.Kind == BackgroundTaskConst.KIND_SIGNATURE_CHECK && (!succeededOnly || t.Status == BackgroundTaskConst.STATUS_SUCCEEDED))
                .OrderByDescending(t => t.Id).Select(t => (int?)t.Id).FirstOrDefault();
            return taskId == null ? null : FindRun(taskId.Value);
        }

        public ViewSignatureCheckRunDto FindRun(int backgroundTaskId)
        {
            _logger.LogInformation($"{nameof(FindRun)} backgroundTaskId={backgroundTaskId}");
            var run = QueryRuns().FirstOrDefault(r => r.BackgroundTaskId == backgroundTaskId)
                ?? throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorTaskNotFound);
            run.Counts = CountByStatus(backgroundTaskId);
            run.DocumentCount = _khoDbContext.SignatureCheckItems.Where(i => i.BackgroundTaskId == backgroundTaskId)
                .Select(i => i.DocumentId).Distinct().Count();
            return run;
        }

        // Các lượt đã chạy, mới nhất trước (không kèm số liệu từng trạng thái)
        public PagingResult<ViewSignatureCheckRunDto> FindRunPaging(FindPagingSignatureCheckRunDto dto)
        {
            _logger.LogInformation($"{nameof(FindRunPaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = QueryRuns().OrderByDescending(r => r.BackgroundTaskId);
            return new PagingResult<ViewSignatureCheckRunDto> { Items = query.Paging(dto).ToList(), TotalItems = query.Count() };
        }

        // Dòng kết quả của một lượt, nặng nhất trước; từ khoá tìm theo mã hồ sơ, mã văn bản, trích yếu, tên tệp, người ký. Kèm việc đã xảy ra với văn bản
        // sau lượt kiểm (đang ở lô ký, đã gia hạn hoặc ký lại, hồ sơ rời kho) để màn khoá dòng không gia hạn được
        public PagingResult<ViewSignatureCheckItemDto> FindItemPaging(int backgroundTaskId, FindPagingSignatureCheckItemDto dto)
        {
            _logger.LogInformation($"{nameof(FindItemPaging)} backgroundTaskId={backgroundTaskId}, dto={JsonSerializer.Serialize(dto)}");
            if (!_khoDbContext.BackgroundTasks.Any(t => t.Id == backgroundTaskId && t.Kind == BackgroundTaskConst.KIND_SIGNATURE_CHECK))
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorTaskNotFound);
            }
            var statuses = dto.Statuses ?? [];
            // Kết quả là vết kiểm tra: hồ sơ / văn bản bị xoá sau lượt vẫn hiện
            var query = from i in _khoDbContext.SignatureCheckItems.AsNoTracking()
                        join x in _khoDbContext.ArchiveDocuments.IgnoreQueryFilters().AsNoTracking() on i.DocumentId equals x.Id
                        join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters().AsNoTracking() on i.DossierId equals d.Id
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters().AsNoTracking() on d.FondsId equals f.Id into fonds
                        from f in fonds.DefaultIfEmpty()
                        let subject = (from v in _khoDbContext.ArchiveDocumentDatas
                                       join field in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals field.Id
                                       where v.DocumentId == i.DocumentId && field.Code == ArchiveConst.ELEMENT_SUBJECT
                                       select v.Value).FirstOrDefault()
                        where i.BackgroundTaskId == backgroundTaskId
                            && (statuses.Count == 0 || statuses.Contains(i.Status))
                            && (dto.FondsId == null || d.FondsId == dto.FondsId)
                            && (String.IsNullOrEmpty(dto.Keyword) || d.FileCode.Contains(dto.Keyword) || x.DocId.Contains(dto.Keyword)
                                || subject!.Contains(dto.Keyword) || x.FileName.Contains(dto.Keyword) || i.SignerName!.Contains(dto.Keyword))
                        orderby i.Status, i.DocumentId, i.SignatureIndex
                        select new ViewSignatureCheckItemDto
                        {
                            Id = i.Id,
                            DossierId = i.DossierId,
                            FileCode = d.FileCode ?? String.Empty,
                            FondsId = d.FondsId,
                            FondsCode = f == null ? null : f.Code,
                            DocumentId = i.DocumentId,
                            DocId = x.DocId,
                            Subject = subject,
                            FileName = x.FileName,
                            IsArchived = !x.Deleted && !d.Deleted && d.Status == ArchiveConst.STATUS_ACTIVE,
                            SignatureIndex = i.SignatureIndex,
                            SignerName = i.SignerName,
                            SerialNumber = i.SerialNumber,
                            Issuer = i.Issuer,
                            CertificateNotAfterUtc = i.CertificateNotAfterUtc,
                            Status = i.Status,
                            Message = i.Message,
                            CheckedDate = i.CheckedDate,
                        };
            var items = query.Paging(dto).ToList();
            var documentIds = items.Select(i => i.DocumentId).Distinct().ToList();
            var openBatches = FindOpenBatches(documentIds);
            var signedDates = _khoDbContext.ArchiveDocumentVersions.Where(v => documentIds.Contains(v.DocumentId))
                .GroupBy(v => v.DocumentId).Select(g => new { g.Key, SignedDate = g.Max(v => v.CreatedDate) }).ToDictionary(x => x.Key, x => x.SignedDate);
            foreach (var item in items)
            {
                item.StatusName = SignatureCheckConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
                item.OpenBatch = openBatches.GetValueOrDefault(item.DocumentId);
                item.SignedDate = signedDates.TryGetValue(item.DocumentId, out var signedDate) && signedDate > item.CheckedDate ? signedDate : null;
            }
            return new PagingResult<ViewSignatureCheckItemDto> { Items = items, TotalItems = query.Count() };
        }

        // Gia hạn dấu thời gian lưu trữ cho các văn bản chọn: một tác vụ nền, mỗi lúc một tác vụ (khoá độc quyền)
        public int StartArchiveTimestamp(StartArchiveTimestampDto dto)
        {
            _logger.LogInformation($"{nameof(StartArchiveTimestamp)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var existingTaskId = _khoDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_ARCHIVE_TIMESTAMP)
                .Select(t => (int?)t.Id)
                .FirstOrDefault();
            if (existingTaskId != null)
            {
                return existingTaskId.Value;
            }
            var documentIds = (dto.DocumentIds ?? []).Distinct().ToList();
            if (documentIds.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorNoDocument);
            }
            if (documentIds.Count > SignatureCheckConst.TIMESTAMP_MAX_DOCUMENTS)
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorTooManyDocuments);
            }
            var documents = (from x in _khoDbContext.ArchiveDocuments.AsNoTracking()
                             join d in _khoDbContext.ArchiveDossiers.AsNoTracking() on x.DossierId equals d.Id
                             where documentIds.Contains(x.Id) && d.Status == ArchiveConst.STATUS_ACTIVE
                             select new { x.Id, x.DocId, x.ObjectKey }).ToList();
            if (documents.Count != documentIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorDocumentNotFound);
            }
            if (documents.Any(x => !x.ObjectKey.EndsWith(ArchiveConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase)))
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorNotPdf);
            }
            // Lô ký chưa xong sẽ ghi đè tệp bằng bản lấy lúc tạo lô, mất dấu thời gian vừa đóng
            var openBatches = FindOpenBatches(documentIds);
            if (openBatches.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorDocumentInOpenBatch, String.Format(SignatureCheckConst.IN_OPEN_BATCH_FORMAT,
                    String.Join(SignatureCheckConst.LIST_JOINER, documents.Where(x => openBatches.ContainsKey(x.Id)).Take(SignatureCheckConst.ERROR_LIST_LIMIT)
                        .Select(x => String.Format(SignatureCheckConst.DOCUMENT_BATCH_FORMAT, x.DocId, openBatches[x.Id].SigningBatchId))), openBatches.Count));
            }
            var taskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_ARCHIVE_TIMESTAMP, SignatureCheckConst.REF_TYPE_CHECK, SignatureCheckConst.REF_ID_ALL,
                dto.RequestId, new ArchiveTimestampTaskParametersDto { DocumentIds = documentIds }, SignatureCheckConst.TIMESTAMP_EXCLUSIVE_KEY);
            AddAuditLog(AuditLogConstants.ACTION_SIGNATURE_CHECK, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SignatureCheckConst.AUDIT_TIMESTAMP_FORMAT, taskId, documentIds.Count), null, new { BackgroundTaskId = taskId, DocumentIds = documentIds });
            _khoDbContext.SaveChanges();
            return taskId;
        }

        // Từng văn bản: nối /DSS + dấu thời gian tài liệu vào bản hiện hành, bản cũ thành phiên bản (như ký số); lỗi một văn bản ghi lại rồi đi tiếp
        public async Task<ArchiveTimestampResultDto> RunArchiveTimestampFromTask(int backgroundTaskId, List<int> documentIds, string userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(RunArchiveTimestampFromTask)} backgroundTaskId={backgroundTaskId}, documentCount={documentIds.Count}");
            var result = new ArchiveTimestampResultDto();
            for (var index = 0; index < documentIds.Count; index++)
            {
                var documentId = documentIds[index];
                try
                {
                    var document = _khoDbContext.ArchiveDocuments.FirstOrDefault(x => x.Id == documentId)
                        ?? throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorDocumentNotFound);
                    var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == document.DossierId);
                    if (dossier.Status != ArchiveConst.STATUS_ACTIVE)
                    {
                        throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorDocumentNotFound);
                    }
                    var pdf = await _archiveTimestampExternal.ApplyAsync(await _fileStorageExternal.DownloadAsync(document.ObjectKey), CancellationToken.None);
                    var versions = _khoDbContext.ArchiveDocumentVersions.Where(v => v.DocumentId == document.Id).OrderBy(v => v.VersionNo).ToList();
                    var versionNo = versions.Count == 0 ? 1 : versions[^1].VersionNo + 1;
                    var originalKey = versions.Count == 0 ? document.ObjectKey : versions[0].ObjectKey;
                    var baseKey = originalKey.EndsWith(ArchiveConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase)
                        ? originalKey[..^ArchiveConst.PDF_EXTENSION.Length]
                        : originalKey;
                    var newKey = baseKey + String.Format(SystemSigningConst.VERSION_FILE_SUFFIX_FORMAT, versionNo + 1);
                    using (var content = new MemoryStream(pdf))
                    {
                        await _fileStorageExternal.UploadPrivateAsync(content, newKey, SigningBatchConst.PDF_CONTENT_TYPE);
                    }
                    var now = GetVietnamTime();
                    _khoDbContext.ArchiveDocumentVersions.Add(new ArchiveDocumentVersion
                    {
                        DocumentId = document.Id,
                        VersionNo = versionNo,
                        ObjectKey = document.ObjectKey,
                        FileSize = document.FileSize,
                        Sha256 = document.Sha256,
                        Reason = SystemSigningConst.VERSION_REASON_ARCHIVE_TIMESTAMP,
                        CreatedBy = userId,
                        CreatedDate = now,
                    });
                    document.ObjectKey = newKey;
                    document.FileSize = pdf.Length;
                    document.Sha256 = Convert.ToHexStringLower(SHA256.HashData(pdf));
                    document.ModifiedBy = userId;
                    document.ModifiedDate = now;
                    dossier.AipOutdated = true;
                    _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOCUMENT, document.Id, PreservationEventConst.TYPE_DIGITAL_SIGNATURE_GENERATION,
                        String.Format(SignatureCheckConst.EVENT_TIMESTAMP_FORMAT, backgroundTaskId), PreservationEventConst.OUTCOME_SUCCESS, userId);
                    _khoDbContext.SaveChanges();
                    result.DoneCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(RunArchiveTimestampFromTask)} backgroundTaskId={backgroundTaskId}, documentId={documentId}");
                    _khoDbContext.ChangeTracker.Clear();
                    result.ErrorCount++;
                    if (result.Errors.Count < SignatureCheckConst.ERROR_LIST_LIMIT)
                    {
                        result.Errors.Add(String.Format(SignatureCheckConst.TIMESTAMP_ERROR_FORMAT, documentId,
                            ex is UserFriendlyException ? ex.Message : SignatureCheckConst.TIMESTAMP_ERROR_MESSAGE));
                    }
                }
                await progress.ReportAsync((index + 1) * BackgroundTaskConst.PROGRESS_DONE / documentIds.Count,
                    String.Format(SignatureCheckConst.PROGRESS_TIMESTAMP_FORMAT, index + 1, documentIds.Count, result.ErrorCount));
            }
            return result;
        }

        // Trạng thái nặng nhất thoả điều kiện: Bị thu hồi > Không hợp lệ > Hết hạn bảo vệ > Sắp hết hạn bảo vệ > Không xác định > Hợp lệ.
        // Chữ ký xét theo thời điểm ký (PAdES): chứng thư hết hạn hoặc bị thu hồi SAU lúc ký đã chứng minh bằng dấu thời gian không làm mất giá trị.
        // Cái hết hạn là sự bảo vệ: đã nhúng bằng chứng (B-LT, B-LTA) thì đến hạn chứng thư máy TSA của dấu thời gian mới nhất; chưa nhúng thì
        // còn phải gia hạn trước khi chứng thư người ký hết hạn, quá hạn đó máy OCSP không còn trả lời để gom bằng chứng
        public static (int Status, string? Message) Classify(SignatureReportDto report, int warningDays, DateTime nowUtc)
        {
            var failed = report.Conditions.Where(c => c.Status == SignatureValidationConst.STATUS_FAIL).Select(c => c.Message).ToList();
            var revoked = report.Conditions
                .Where(c => c.Code == SignatureValidationConst.CONDITION_VALIDITY && c.Status == SignatureValidationConst.STATUS_FAIL)
                .Select(c => c.Message)
                .Where(m => m.Contains(SignatureCheckConst.REVOKED_MARKER, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (revoked.Count > 0)
            {
                return (SignatureCheckConst.STATUS_REVOKED, String.Join(SignatureCheckConst.MESSAGE_JOINER, revoked));
            }
            if (report.Conclusion == SignatureValidationConst.CONCLUSION_INVALID)
            {
                return (SignatureCheckConst.STATUS_INVALID, String.Join(SignatureCheckConst.MESSAGE_JOINER, failed.Concat(report.Warnings)));
            }
            var hasEvidence = report.PadesLevel == SignatureValidationConst.PADES_B_LT || report.PadesLevel == SignatureValidationConst.PADES_B_LTA;
            var protectedUntil = hasEvidence ? report.ProtectedUntilUtc
                : report.ProtectedUntilUtc == null || report.CertificateNotAfterUtc < report.ProtectedUntilUtc ? report.CertificateNotAfterUtc : report.ProtectedUntilUtc;
            if (protectedUntil is DateTime notAfter)
            {
                var notAfterVietnam = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(notAfter, DateTimeKind.Utc), VietnamTimeZone);
                if (notAfter < nowUtc)
                {
                    return (SignatureCheckConst.STATUS_EXPIRED, String.Format(CultureInfo.InvariantCulture, SignatureCheckConst.MESSAGE_EXPIRED_FORMAT, notAfterVietnam));
                }
                // Ngày lịch: so theo ngày Việt Nam, không theo giờ
                var daysLeft = (notAfterVietnam.Date - TimeZoneInfo.ConvertTimeFromUtc(nowUtc, VietnamTimeZone).Date).Days;
                if (daysLeft <= warningDays)
                {
                    return (SignatureCheckConst.STATUS_EXPIRING,
                        String.Format(CultureInfo.InvariantCulture, SignatureCheckConst.MESSAGE_EXPIRING_FORMAT, notAfterVietnam, daysLeft));
                }
            }
            if (report.Conclusion == SignatureValidationConst.CONCLUSION_UNKNOWN)
            {
                var unknown = report.Conditions.Where(c => c.Status == SignatureValidationConst.STATUS_UNKNOWN).Select(c => c.Message);
                return (SignatureCheckConst.STATUS_UNKNOWN, String.Join(SignatureCheckConst.MESSAGE_JOINER, unknown.Concat(report.Warnings)));
            }
            return (SignatureCheckConst.STATUS_VALID, report.Warnings.Count == 0 ? null : String.Join(SignatureCheckConst.MESSAGE_JOINER, report.Warnings));
        }

        // Lô ký chưa xong đang giữ văn bản: lô đã huỷ / đã xoá (query filter bỏ) và tệp đã giao xong thì không giữ nữa
        private Dictionary<int, SignatureCheckOpenBatchDto> FindOpenBatches(List<int> documentIds)
        {
            var currentUserId = getCurrentUserId();
            return (from x in _khoDbContext.SystemSigningItems.AsNoTracking()
                    join b in _khoDbContext.SigningBatches.AsNoTracking() on x.SigningBatchId equals b.Id
                    join u in _khoDbContext.Users.AsNoTracking() on b.CreatedBy equals u.Id into users
                    from u in users.DefaultIfEmpty()
                    where x.RefType == SystemSigningConst.REF_TYPE_ARCHIVE_DOCUMENT && documentIds.Contains(x.RefId) && x.AppliedDate == null
                        && SystemSigningConst.UNFINISHED_BATCH_STATUSES.Contains(b.Status)
                    orderby b.Id
                    select new { x.RefId, b.Id, CreatedByName = u == null ? b.CreatedBy : u.FullName, IsOwner = b.CreatedBy == currentUserId })
                   .AsEnumerable()
                   .GroupBy(x => x.RefId)
                   .ToDictionary(g => g.Key, g => g.Select(x => new SignatureCheckOpenBatchDto { SigningBatchId = x.Id, CreatedByName = x.CreatedByName, IsOwner = x.IsOwner }).Last());
        }

        private IQueryable<ViewSignatureCheckRunDto> QueryRuns()
        {
            return from t in _khoDbContext.BackgroundTasks.AsNoTracking()
                   join u in _khoDbContext.Users.AsNoTracking() on t.CreatedByUserId equals u.Id into users
                   from u in users.DefaultIfEmpty()
                   where t.Kind == BackgroundTaskConst.KIND_SIGNATURE_CHECK
                   select new ViewSignatureCheckRunDto
                   {
                       BackgroundTaskId = t.Id,
                       Status = t.Status,
                       Progress = t.Progress,
                       ProgressText = t.ProgressText,
                       ErrorMessage = t.ErrorMessage,
                       IsScheduled = t.CreatedByUserId == AuditLogConstants.SYSTEM_USER,
                       CreatedByName = u == null ? null : u.FullName,
                       CreatedDate = t.CreatedDate,
                       StartedDate = t.StartedDate,
                       FinishedDate = t.FinishedDate,
                   };
        }

        // Đủ mọi trạng thái theo thứ tự nặng → nhẹ, trạng thái không có dòng là 0
        private List<SignatureCheckCountDto> CountByStatus(int backgroundTaskId)
        {
            var counts = _khoDbContext.SignatureCheckItems.Where(i => i.BackgroundTaskId == backgroundTaskId)
                .GroupBy(i => i.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionary(x => x.Key, x => x.Count);
            return SignatureCheckConst.STATUS_NAMES.OrderBy(s => s.Key)
                .Select(s => new SignatureCheckCountDto { Status = s.Key, StatusName = s.Value, Count = counts.GetValueOrDefault(s.Key) })
                .ToList();
        }

        private static string? Cut(string? value, int maxLength) => value == null || value.Length <= maxLength ? value : value[..maxLength];
    }
}
