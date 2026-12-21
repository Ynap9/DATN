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
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class SignatureCheckService : BaseService, ISignatureCheckService
    {
        // Lưu kết quả theo từng nhóm văn bản để lượt dài không giữ hàng chục nghìn dòng trong bộ nhớ
        private const int SAVE_BATCH_DOCUMENTS = 50;
        // Kiểm văn bản còn trống rồi mới tạo lô: hai người gửi cùng lúc phải lần lượt, không thì một văn bản vào hai lô
        private static readonly SemaphoreSlim ResignLock = new(1, 1);

        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ISignatureValidatorExternal _signatureValidatorExternal;
        private readonly ISystemSigningService _systemSigningService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly INotificationService _notificationService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IPermissionService _permissionService;
        private readonly IAccessLogService _accessLogService;

        public SignatureCheckService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SignatureCheckService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IFileStorageExternal fileStorageExternal, ISignatureValidatorExternal signatureValidatorExternal,
            ISystemSigningService systemSigningService, IBackgroundTaskService backgroundTaskService, INotificationService notificationService,
            IBusinessRuleService businessRuleService, IPermissionService permissionService, IAccessLogService accessLogService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
            _signatureValidatorExternal = signatureValidatorExternal;
            _systemSigningService = systemSigningService;
            _backgroundTaskService = backgroundTaskService;
            _notificationService = notificationService;
            _businessRuleService = businessRuleService;
            _permissionService = permissionService;
            _accessLogService = accessLogService;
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
                if (isDestroyed)
                {
                    destroyedCount++;
                }
                foreach (var item in isDestroyed ? [] : BuildItems(reports, readError, warningDays, checkedDate, _timeProvider.GetUtcNow().UtcDateTime))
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
                await NotifyWarningAsync(backgroundTaskId, warnings);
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
        // sau lượt kiểm (đang ở lô ký, đã ký lại, hồ sơ rời kho) để màn khoá dòng không ký lại được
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

        // Ký lại các văn bản chọn: tạo lô ký hệ thống, ký xong thì tệp cũ thành phiên bản, tệp mới là bản hiện hành
        public async Task<CreateResignBatchResultDto> CreateResignBatch(CreateResignBatchDto dto)
        {
            _logger.LogInformation($"{nameof(CreateResignBatch)} dto={JsonSerializer.Serialize(dto)}");
            var documentIds = (dto.DocumentIds ?? []).Distinct().ToList();
            if (documentIds.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorNoDocument);
            }
            if (documentIds.Count > SignatureCheckConst.RESIGN_MAX_DOCUMENTS)
            {
                throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorTooManyDocuments);
            }
            await ResignLock.WaitAsync();
            try
            {
                var documents = (from x in _khoDbContext.ArchiveDocuments.AsNoTracking()
                                 join d in _khoDbContext.ArchiveDossiers.AsNoTracking() on x.DossierId equals d.Id
                                 where documentIds.Contains(x.Id) && d.Status == ArchiveConst.STATUS_ACTIVE
                                 orderby x.DossierId, x.OrderNo
                                 select new { x.Id, x.DocId, x.FileName, x.ObjectKey }).ToList();
                if (documents.Count != documentIds.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorDocumentNotFound);
                }
                if (documents.Any(x => !x.ObjectKey.EndsWith(ArchiveConst.PDF_EXTENSION, StringComparison.OrdinalIgnoreCase)))
                {
                    throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorNotPdf);
                }
                // Lô sau lấy tệp nguồn lúc tạo lô, nên văn bản ở hai lô thì chữ ký của lô ký trước bị mất khỏi bản hiện hành
                var openBatches = FindOpenBatches(documentIds);
                if (openBatches.Count > 0)
                {
                    throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorDocumentInOpenBatch, String.Format(SignatureCheckConst.IN_OPEN_BATCH_FORMAT,
                        String.Join(SignatureCheckConst.LIST_JOINER, documents.Where(x => openBatches.ContainsKey(x.Id)).Take(SignatureCheckConst.ERROR_LIST_LIMIT)
                            .Select(x => String.Format(SignatureCheckConst.DOCUMENT_BATCH_FORMAT, x.DocId, openBatches[x.Id].SigningBatchId))), openBatches.Count));
                }
                var signingBatchId = await _systemSigningService.CreateBatch(new CreateSystemSigningBatchDto
                {
                    TemplateId = dto.TemplateId,
                    SignedFolderName = String.Format(CultureInfo.InvariantCulture, SignatureCheckConst.RESIGN_FOLDER_FORMAT, GetVietnamTime()),
                    Sources = documents.Select(x => new SystemSigningSourceDto
                    {
                        RefType = SystemSigningConst.REF_TYPE_ARCHIVE_DOCUMENT,
                        RefId = x.Id,
                        FileName = x.FileName,
                        SourceObjectKey = x.ObjectKey,
                    }).ToList(),
                });
                AddAuditLog(AuditLogConstants.ACTION_SIGNATURE_CHECK, AuditLogConstants.ACTION_TYPE_CREATE,
                    String.Format(SignatureCheckConst.AUDIT_RESIGN_FORMAT, signingBatchId, documents.Count), null,
                    new { SigningBatchId = signingBatchId, dto.TemplateId, DocumentIds = documents.Select(x => x.Id).ToList() });
                _khoDbContext.SaveChanges();
                return new CreateResignBatchResultDto { SigningBatchId = signingBatchId };
            }
            finally
            {
                ResignLock.Release();
            }
        }

        // Lịch sử phiên bản của văn bản, mới nhất trước: dòng hiện hành rồi các tệp cũ; lý do / ngày / người là của lần tạo ra phiên bản đó
        public List<ViewDocumentVersionDto> FindDocumentVersions(int documentId)
        {
            _logger.LogInformation($"{nameof(FindDocumentVersions)} documentId={documentId}");
            ArchiveQueryHelper.EnsureDocumentVisible(_khoDbContext, _permissionService, getCurrentUserId(), documentId);
            var document = _khoDbContext.ArchiveDocuments.AsNoTracking().FirstOrDefault(x => x.Id == documentId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            // Dòng ArchiveDocumentVersion lưu tệp cũ kèm lý do / ngày / người của lần thay tệp đó, tức lần tạo ra phiên bản kế tiếp
            var replaced = (from v in _khoDbContext.ArchiveDocumentVersions.AsNoTracking()
                            join u in _khoDbContext.Users.AsNoTracking() on v.CreatedBy equals u.Id into users
                            from u in users.DefaultIfEmpty()
                            where v.DocumentId == documentId
                            orderby v.VersionNo
                            select new { v.Id, v.VersionNo, v.Reason, v.CreatedDate, CreatedByName = u == null ? v.CreatedBy : u.FullName, v.FileSize, v.Sha256 }).ToList();
            var versions = replaced.Select(v => new ViewDocumentVersionDto { VersionId = v.Id, VersionNo = v.VersionNo, FileSize = v.FileSize, Sha256 = v.Sha256 }).ToList();
            versions.Add(new ViewDocumentVersionDto
            {
                VersionNo = replaced.Count == 0 ? 1 : replaced[^1].VersionNo + 1,
                IsCurrent = true,
                FileSize = document.FileSize,
                Sha256 = document.Sha256,
            });
            // Phiên bản đầu là tệp lúc nạp gói
            versions[0].ReasonName = SignatureCheckConst.VERSION_REASON_IMPORT_NAME;
            versions[0].CreatedDate = document.CreatedDate;
            versions[0].CreatedByName = _khoDbContext.Users.Where(u => u.Id == document.CreatedBy).Select(u => u.FullName).FirstOrDefault() ?? document.CreatedBy;
            for (var index = 0; index < replaced.Count; index++)
            {
                versions[index + 1].Reason = replaced[index].Reason;
                versions[index + 1].ReasonName = SignatureCheckConst.VERSION_REASON_NAMES.GetValueOrDefault(replaced[index].Reason);
                versions[index + 1].CreatedDate = replaced[index].CreatedDate;
                versions[index + 1].CreatedByName = replaced[index].CreatedByName;
            }
            versions.Reverse();
            return versions;
        }

        // URL tạm mở PDF phiên bản cũ, ghi nhật ký truy cập như mở văn bản
        public ViewDocumentVersionFileUrlDto FindVersionFileUrl(int versionId)
        {
            _logger.LogInformation($"{nameof(FindVersionFileUrl)} versionId={versionId}");
            var version = _khoDbContext.ArchiveDocumentVersions.AsNoTracking().FirstOrDefault(v => v.Id == versionId)
                ?? throw new UserFriendlyException(ErrorCodes.SignatureCheckErrorVersionNotFound);
            ArchiveQueryHelper.EnsureDocumentVisible(_khoDbContext, _permissionService, getCurrentUserId(), version.DocumentId);
            var document = (from x in _khoDbContext.ArchiveDocuments.AsNoTracking()
                            join d in _khoDbContext.ArchiveDossiers.AsNoTracking() on x.DossierId equals d.Id
                            where x.Id == version.DocumentId && d.Status != ArchiveConst.STATUS_REJECTED
                            select new { x.DossierId, x.FileName })
                           .FirstOrDefault()
                           ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            ArchiveQueryHelper.EnsureNotDestroyed(_khoDbContext, document.DossierId);
            _accessLogService.Add(AccessLogConst.ACTION_VIEW_DOCUMENT, document.DossierId, version.DocumentId);
            return new ViewDocumentVersionFileUrlDto
            {
                Url = _fileStorageExternal.GetTemporaryUrl(version.ObjectKey, document.FileName,
                    TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true),
                FileName = document.FileName,
            };
        }

        // Một văn bản: mỗi chữ ký một dòng; chưa ký / đọc lỗi một dòng
        private static List<SignatureCheckItem> BuildItems(List<SignatureReportDto>? reports, string? readError, int warningDays, DateTime checkedDate, DateTime nowUtc)
        {
            if (readError != null)
            {
                return [new SignatureCheckItem
                {
                    Status = SignatureCheckConst.STATUS_ERROR,
                    Message = Cut(String.Format(SignatureCheckConst.MESSAGE_READ_ERROR_FORMAT, readError), SignatureCheckConst.MESSAGE_MAX_LENGTH),
                    CheckedDate = checkedDate,
                }];
            }
            if (reports == null || reports.Count == 0)
            {
                return [new SignatureCheckItem
                {
                    Status = SignatureCheckConst.STATUS_NO_SIGNATURE,
                    Message = SignatureCheckConst.MESSAGE_NO_SIGNATURE,
                    CheckedDate = checkedDate,
                }];
            }
            return reports.Select(report =>
            {
                var (status, message) = Classify(report, warningDays, nowUtc);
                return new SignatureCheckItem
                {
                    SignatureIndex = report.Index,
                    SignerName = Cut(report.SignerName, SignatureCheckConst.SIGNER_MAX_LENGTH),
                    SerialNumber = Cut(report.SerialNumber, SignatureCheckConst.SERIAL_MAX_LENGTH),
                    Issuer = Cut(report.Issuer, SignatureCheckConst.ISSUER_MAX_LENGTH),
                    CertificateNotAfterUtc = report.CertificateNotAfterUtc,
                    Status = status,
                    Message = Cut(message, SignatureCheckConst.MESSAGE_MAX_LENGTH),
                    CheckedDate = checkedDate,
                };
            }).ToList();
        }

        // Trạng thái nặng nhất thoả điều kiện: Bị thu hồi > Không hợp lệ > Đã hết hạn > Sắp hết hạn > Không xác định > Hợp lệ.
        // Thu hồi trước lúc ký làm điều kiện hiệu lực FAIL, thu hồi sau lúc ký chỉ là cảnh báo; cả hai đều cần ký lại
        public static (int Status, string? Message) Classify(SignatureReportDto report, int warningDays, DateTime nowUtc)
        {
            var failed = report.Conditions.Where(c => c.Status == SignatureValidationConst.STATUS_FAIL).Select(c => c.Message).ToList();
            var revoked = report.Conditions
                .Where(c => c.Code == SignatureValidationConst.CONDITION_VALIDITY && c.Status == SignatureValidationConst.STATUS_FAIL)
                .Select(c => c.Message)
                .Concat(report.Warnings)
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
            if (report.CertificateNotAfterUtc is DateTime notAfter)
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

        private async Task NotifyWarningAsync(int backgroundTaskId, List<SignatureCheckCountDto> warnings)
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
                UserIds = ArchiveQueryHelper.FindUserIdsWithPermission(_khoDbContext, PermissionConstants.FUNCTION_SIGNATURE_CHECK_UPDATE),
                IncludeAdmins = true,
                Body = String.Format(SignatureCheckConst.NOTIFY_BODY_FORMAT, subject, counts),
            });
        }

        private static string? Cut(string? value, int maxLength) => value == null || value.Length <= maxLength ? value : value[..maxLength];
    }
}
