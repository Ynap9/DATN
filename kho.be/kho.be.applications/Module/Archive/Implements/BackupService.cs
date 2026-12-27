using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.Backup;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using kho.be.shared.Utils;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Data;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    // Sao lưu sang bộ thứ hai (TT05 Đ30, NĐ 113 Đ21–22): lượt Gia tăng / Đầy đủ gồm bản CSDL + tệp kho file + manifest, kiểm ngay sau khi chép,
    // giữ theo chu kỳ, nhật ký / biên bản / báo cáo quý / hồ sơ quá trình sao lưu. Còn lượt Đang chạy thì bộ lọc khoá ghi chặn thêm / sửa / xoá
    public class BackupService : BaseService, IBackupService
    {
        private readonly IBackupStorageExternal _backupStorageExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly INotificationService _notificationService;
        private readonly IFormTemplateService _formTemplateService;
        private readonly IExcelExternal _excelExternal;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IBackupIncidentService _backupIncidentService;
        private readonly IPermissionService _permissionService;
        private readonly BackupSettings _backupSettings;
        private readonly S3Settings _s3Settings;
        // Manifest đã đọc của các lượt trong một lần thực hiện huỷ: huỷ nhiều dòng không tải lại manifest từng dòng
        private readonly Dictionary<int, BackupManifestDto> _manifests = [];

        public BackupService(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackupService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackupStorageExternal backupStorageExternal, IFileStorageExternal fileStorageExternal, IBackgroundTaskService backgroundTaskService,
            INotificationService notificationService, IFormTemplateService formTemplateService, IExcelExternal excelExternal,
            IBusinessRuleService businessRuleService, IBackupIncidentService backupIncidentService, IPermissionService permissionService,
            IOptions<BackupSettings> backupSettings, IOptions<S3Settings> s3Settings)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backupStorageExternal = backupStorageExternal;
            _fileStorageExternal = fileStorageExternal;
            _backgroundTaskService = backgroundTaskService;
            _notificationService = notificationService;
            _formTemplateService = formTemplateService;
            _excelExternal = excelExternal;
            _businessRuleService = businessRuleService;
            _backupIncidentService = backupIncidentService;
            _permissionService = permissionService;
            _backupSettings = backupSettings.Value;
            _s3Settings = s3Settings.Value;
        }

        // "Sao lưu ngay" (loại 1 / 2): tạo lượt Đang chạy (khoá ghi bắt đầu từ đây) rồi chạy bằng tác vụ nền có tiến độ
        public int Start(StartBackupDto dto)
        {
            _logger.LogInformation($"{nameof(Start)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            // Bấm lại cùng RequestId (lỗi mạng) trả lượt cũ
            var existingRunId = _khoDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_BACKUP_RUN)
                .Select(t => t.RefId).FirstOrDefault();
            if (existingRunId != null)
            {
                return int.Parse(existingRunId, CultureInfo.InvariantCulture);
            }
            if (dto.Kind is not (BackupConst.KIND_INCREMENTAL or BackupConst.KIND_MONTHLY_FULL))
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorKindInvalid);
            }
            CheckConfig();
            var run = CreateRun(dto.Kind, BackupConst.TRIGGER_MANUAL, currentUserId);
            AddAuditLog(AuditLogConstants.ACTION_BACKUP, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(BackupConst.AUDIT_START_FORMAT, run.Id, BackupConst.KIND_NAMES[run.Kind]), null, new { run.Id, run.Kind, run.BaseRunId });
            _khoDbContext.SaveChanges();
            // Không đưa được vào tác vụ nền thì chốt Lỗi để lượt không giữ khoá ghi
            try
            {
                run.BackgroundTaskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_BACKUP_RUN, BackupConst.REF_TYPE_RUN,
                    run.Id.ToString(CultureInfo.InvariantCulture), dto.RequestId, new BackupRunParametersDto { RunId = run.Id }, BackupConst.EXCLUSIVE_KEY_RUN);
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Start)} runId={run.Id}");
                MarkError(run.Id, ex is UserFriendlyException ? ex.Message : BackupConst.ERROR_INTERRUPTED);
                throw;
            }
            return run.Id;
        }

        // Job hằng ngày (Gia tăng) / ngày 1 hằng tháng (Đầy đủ, tự nâng loại 3): chạy luôn trong job, không qua tác vụ nền vì không có người tạo.
        // Đang có lượt khác chạy thì chờ tối đa 30 phút để lượt tháng không bị bỏ; lỗi đã ghi vào lượt và báo người có quyền
        public async Task RunScheduled(int kind)
        {
            _logger.LogInformation($"{nameof(RunScheduled)} kind={kind}");
            // Máy chưa cấu hình bộ thứ hai (dev dùng chung CSDL) thì không tạo lượt Lỗi mỗi ngày
            if (!_backupStorageExternal.IsConfigured)
            {
                _logger.LogWarning($"{nameof(RunScheduled)} kind={kind}: chưa cấu hình bộ sao lưu thứ hai, bỏ lượt");
                return;
            }
            RecoverInterrupted();
            var deadline = GetVietnamTime().AddMinutes(BackupConst.WAIT_TASKS_TIMEOUT_MINUTES);
            while (_khoDbContext.BackupRuns.Any(r => r.Status == BackupConst.STATUS_RUNNING))
            {
                if (GetVietnamTime() > deadline)
                {
                    _logger.LogWarning($"{nameof(RunScheduled)} kind={kind}: còn lượt khác Đang chạy, bỏ lượt này");
                    return;
                }
                await Task.Delay(TimeSpan.FromSeconds(BackupConst.WAIT_POLL_SECONDS));
                RecoverInterrupted();
            }
            BackupRun run;
            try
            {
                run = CreateRun(kind, BackupConst.TRIGGER_JOB, null);
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning($"{nameof(RunScheduled)} kind={kind}: {ex.Message}");
                return;
            }
            try
            {
                await RunFromJob(run.Id, null);
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning($"{nameof(RunScheduled)} runId={run.Id}: {ex.Message}");
            }
        }

        // Chạy một lượt: chờ tác vụ nền khác, sao lưu CSDL (FULL / DIFFERENTIAL, CHECKSUM) rồi RESTORE VERIFYONLY, chép tệp, ghi manifest, kiểm
        // bộ thứ hai (Đ30.3d). Lỗi thì lượt Lỗi kèm lý do, báo người có quyền Backup.Update
        public async Task<BackupRunResultDto> RunFromJob(int runId, IBackgroundTaskProgress? progress)
        {
            _logger.LogInformation($"{nameof(RunFromJob)} runId={runId}");
            var run = GetRun(runId);
            if (run.Status != BackupConst.STATUS_RUNNING)
            {
                return ToResult(run);
            }
            var reporter = new BackupRunProgressDto(() =>
            {
                var heartbeatDate = GetVietnamTime();
                _khoDbContext.BackupRuns.Where(r => r.Id == runId && r.Status == BackupConst.STATUS_RUNNING)
                    .ExecuteUpdate(u => u.SetProperty(r => r.HeartbeatDate, heartbeatDate));
            }, progress);
            try
            {
                CheckConfig();
                // Chờ tới khi không còn tác vụ nền nào khác chưa xong (ký, dựng AIP, nạp gói, nén, nhập / xuất…), tối đa 30 phút. Tính cả tác vụ Chờ /
                // Đang thử lại vì worker vẫn nhặt chúng giữa lượt; khoá ghi đã chặn tạo tác vụ mới nên số phải chờ không tăng thêm
                var waitDeadline = GetVietnamTime().AddMinutes(BackupConst.WAIT_TASKS_TIMEOUT_MINUTES);
                while (true)
                {
                    var running = _khoDbContext.BackgroundTasks.AsNoTracking()
                        .Count(t => (t.Status == BackgroundTaskConst.STATUS_WAITING || t.Status == BackgroundTaskConst.STATUS_RUNNING
                                || t.Status == BackgroundTaskConst.STATUS_RETRYING)
                            && t.Kind != BackgroundTaskConst.KIND_BACKUP_RUN);
                    if (running == 0)
                    {
                        break;
                    }
                    if (GetVietnamTime() > waitDeadline)
                    {
                        throw new UserFriendlyException(ErrorCodes.BackupErrorWaitTimeout);
                    }
                    await reporter.ReportAsync(0, String.Format(BackupConst.PROGRESS_WAITING_FORMAT, running));
                    await Task.Delay(TimeSpan.FromSeconds(BackupConst.WAIT_POLL_SECONDS));
                }
                // Thư mục của lượt có thể còn tệp của lần chạy dở trước (tác vụ chạy lại): làm lại từ đầu
                await reporter.KeepAliveAsync(_backupStorageExternal.DeleteByPrefixAsync(run.BackupPrefix!));

                var manifest = new BackupManifestDto { RunId = run.Id, Kind = run.Kind, BaseRunId = run.BaseRunId, StartedDate = run.StartedDate };
                var verifyError = await BackupDatabaseAsync(run, reporter);
                manifest.DatabaseFileKey = run.DatabaseFileKey;
                manifest.DatabaseBytes = run.DatabaseBytes;

                await reporter.ReportAsync(BackupConst.PROGRESS_COPY_START, BackupConst.PROGRESS_LISTING);
                // Gia tăng: object sửa sau lúc lượt nền BẮT ĐẦU (tệp ghi trong lúc lượt nền chạy vẫn được lượt này chép), lùi thêm một khoảng vì
                // LastModified do đồng hồ MinIO ghi (lệch với máy chạy API, cắt tới giây): chép thừa vài tệp vô hại, bỏ sót thì mất dữ liệu
                DateTime? modifiedAfterUtc = null;
                if (run.BaseRunId != null)
                {
                    var baseStarted = _khoDbContext.BackupRuns.Where(r => r.Id == run.BaseRunId).Select(r => r.StartedDate).First();
                    modifiedAfterUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(baseStarted, DateTimeKind.Unspecified), VietnamTimeZone)
                        .AddMinutes(-BackupConst.INCREMENTAL_CLOCK_MARGIN_MINUTES);
                }
                var sources = new List<StorageObjectInfo>();
                await foreach (var item in _fileStorageExternal.ListAsync(StringUtils.TrimToNull(_backupSettings.SourcePrefix), modifiedAfterUtc))
                {
                    sources.Add(item);
                }
                for (var i = 0; i < sources.Count; i++)
                {
                    var copied = await reporter.KeepAliveAsync(_backupStorageExternal.CopyFromPrimaryAsync(sources[i].Key, run.BackupPrefix + sources[i].Key));
                    manifest.Objects.Add(new BackupManifestObjectDto { Key = sources[i].Key, Size = copied.Size, Sha256 = copied.Sha256 });
                    await reporter.ReportAsync(BackupConst.PROGRESS_COPY_START + (i + 1) * (BackupConst.PROGRESS_COPY_END - BackupConst.PROGRESS_COPY_START) / sources.Count,
                        String.Format(BackupConst.PROGRESS_COPY_FORMAT, i + 1, sources.Count));
                }
                run.ObjectCount = manifest.Objects.Count;
                run.TotalBytes = manifest.Objects.Sum(o => o.Size);
                run.ManifestKey = run.BackupPrefix + BackupConst.MANIFEST_FILE_NAME;
                await using (var manifestStream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(manifest)))
                {
                    await _backupStorageExternal.UploadAsync(manifestStream, run.ManifestKey, BackupConst.MANIFEST_CONTENT_TYPE);
                }

                await reporter.ReportAsync(BackupConst.PROGRESS_CHECK_PERCENT, BackupConst.PROGRESS_CHECK);
                // Đ30.3d: mọi object trong manifest có trên bộ thứ hai và cùng dung lượng; bản CSDL có, cùng dung lượng, đạt VERIFYONLY
                var listed = await ListRunObjectsAsync(run);
                var fileErrors = FindFileErrors(run, manifest, listed);
                var notes = new List<string>();
                var missing = fileErrors.Where(e => e.Kind == BackupConst.FILE_ERROR_MISSING).Select(e => e.ObjectKey).ToList();
                var sizeMismatch = fileErrors.Where(e => e.Kind == BackupConst.FILE_ERROR_SIZE).Select(e => e.ObjectKey).ToList();
                if (missing.Count > 0)
                {
                    notes.Add(String.Format(BackupConst.CHECK_MISSING_FORMAT, missing.Count, String.Join(BackupConst.LIST_SEPARATOR, missing.Take(BackupConst.CHECK_LIST_LIMIT))));
                }
                if (sizeMismatch.Count > 0)
                {
                    notes.Add(String.Format(BackupConst.CHECK_SIZE_FORMAT, sizeMismatch.Count, String.Join(BackupConst.LIST_SEPARATOR, sizeMismatch.Take(BackupConst.CHECK_LIST_LIMIT))));
                }
                if (run.DatabaseFileKey == null || !listed.TryGetValue(run.DatabaseFileKey, out var databaseSize) || databaseSize != run.DatabaseBytes)
                {
                    notes.Add(BackupConst.CHECK_DATABASE_MISSING);
                }
                if (verifyError != null)
                {
                    notes.Add(String.Format(BackupConst.CHECK_VERIFY_FAILED_FORMAT, verifyError));
                }
                run.Status = notes.Count == 0 ? BackupConst.STATUS_PASSED : BackupConst.STATUS_NOT_PASSED;
                run.CheckNote = StringUtils.Truncate(notes.Count == 0 ? String.Format(BackupConst.CHECK_PASSED_FORMAT, run.ObjectCount)
                    : String.Join(BackupConst.NOTE_SEPARATOR, notes), BackupConst.TEXT_MAX_LENGTH);
                run.FinishedDate = GetVietnamTime();
                run.HeartbeatDate = run.FinishedDate;
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex) when (ex is not UserFriendlyException { ErrorCode: ErrorCodes.CoreErrorBackgroundTaskClosed })
            {
                var message = ex is UserFriendlyException ? ex.Message : String.Format(BackupConst.ERROR_UNEXPECTED_FORMAT, ex.Message);
                _logger.LogError(ex, $"{nameof(RunFromJob)} runId={run.Id}");
                MarkError(run.Id, message);
                await NotifyAsync(NotificationConst.TYPE_BACKUP_FAILED, run.Id,
                    String.Format(BackupConst.NOTIFY_ERROR_FORMAT, run.Id, BackupConst.KIND_NAMES[run.Kind], message));
                // Không kèm lỗi gốc để tác vụ nền không thử lại một lượt đã chốt Lỗi
                throw new UserFriendlyException(ex is UserFriendlyException userFriendly ? userFriendly.ErrorCode : ErrorCodes.InternalServerError, message);
            }
            if (run.Status == BackupConst.STATUS_NOT_PASSED)
            {
                await NotifyAsync(NotificationConst.TYPE_BACKUP_NOT_PASSED, run.Id,
                    String.Format(BackupConst.NOTIFY_NOT_PASSED_FORMAT, run.Id, BackupConst.KIND_NAMES[run.Kind], run.CheckNote));
            }
            return ToResult(run);
        }

        // Tác vụ nền chốt Lỗi (kể cả watchdog) mà lượt còn Đang chạy thì chốt Lỗi để nhả khoá ghi
        public void FailInterrupted(int runId, string? message)
        {
            _logger.LogInformation($"{nameof(FailInterrupted)} runId={runId}");
            MarkError(runId, message ?? BackupConst.ERROR_INTERRUPTED);
        }

        // Lượt Đang chạy mất nhịp sống quá hạn (máy chủ dừng giữa chừng) hoặc tác vụ nền đã chốt thì chốt Lỗi
        public int RecoverInterrupted()
        {
            var cutoff = GetVietnamTime().AddMinutes(-BackupConst.HEARTBEAT_TIMEOUT_MINUTES);
            var stale = (from r in _khoDbContext.BackupRuns
                         join t in _khoDbContext.BackgroundTasks on r.BackgroundTaskId equals t.Id into tasks
                         from t in tasks.DefaultIfEmpty()
                         where r.Status == BackupConst.STATUS_RUNNING
                            && ((r.HeartbeatDate ?? r.StartedDate) < cutoff
                                || (t != null && (t.Status == BackgroundTaskConst.STATUS_SUCCEEDED || t.Status == BackgroundTaskConst.STATUS_FAILED)))
                         select r.Id).ToList();
            foreach (var id in stale)
            {
                _logger.LogWarning($"{nameof(RecoverInterrupted)} runId={id}");
                MarkError(id, BackupConst.ERROR_INTERRUPTED);
            }
            return stale.Count;
        }

        // Giữ theo chu kỳ (BACKUP_RETENTION_MONTHS): xoá tệp trên bộ thứ hai của lượt Đầy đủ tháng quá hạn giữ và lượt Gia tăng khi đã có lượt Đầy đủ
        // Đạt sau nó; lượt Đầy đủ 03 năm không tự xoá. Lượt Lỗi (mọi loại) chỉ còn tệp dở, không dùng phục hồi được nên dọn luôn.
        // Dòng lượt giữ lại (đánh dấu Đã dọn) cho nhật ký
        public async Task<BackupPurgeResultDto> Purge()
        {
            var recovered = RecoverInterrupted();
            var now = GetVietnamTime();
            var months = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_BACKUP_RETENTION_MONTHS) ?? 0);
            _logger.LogInformation($"{nameof(Purge)} months={months}");
            if (!_backupStorageExternal.IsConfigured)
            {
                _logger.LogWarning($"{nameof(Purge)}: chưa cấu hình bộ sao lưu thứ hai, bỏ dọn");
                return new BackupPurgeResultDto { RecoveredCount = recovered };
            }
            var runs = _khoDbContext.BackupRuns.Where(r => r.Status != BackupConst.STATUS_RUNNING && r.PurgedDate == null && r.BackupPrefix != null).ToList();
            var passedFullDates = _khoDbContext.BackupRuns
                .Where(r => r.Status == BackupConst.STATUS_PASSED && (r.Kind == BackupConst.KIND_MONTHLY_FULL || r.Kind == BackupConst.KIND_THREE_YEAR_FULL))
                .Select(r => r.StartedDate).ToList();
            var targets = runs.Where(r => r.Status == BackupConst.STATUS_ERROR || r.Kind switch
            {
                BackupConst.KIND_MONTHLY_FULL => months > 0 && r.StartedDate < now.AddMonths(-months),
                BackupConst.KIND_INCREMENTAL => passedFullDates.Any(d => d > r.StartedDate),
                _ => false,
            }).ToList();
            foreach (var run in targets)
            {
                await _backupStorageExternal.DeleteByPrefixAsync(run.BackupPrefix!);
                run.PurgedDate = GetVietnamTime();
                run.ModifiedBy = AuditLogConstants.SYSTEM_USER;
                run.ModifiedDate = run.PurgedDate;
                _khoDbContext.SaveChanges();
            }
            if (targets.Count > 0)
            {
                AddAuditLog(AuditLogConstants.ACTION_BACKUP, AuditLogConstants.ACTION_TYPE_DELETE, String.Format(BackupConst.AUDIT_PURGE_FORMAT, targets.Count),
                    null, new { RunIds = targets.Select(r => r.Id).ToList() }, AuditLogConstants.SYSTEM_USER);
                _khoDbContext.SaveChanges();
            }
            return new BackupPurgeResultDto { PurgedCount = targets.Count, RecoveredCount = recovered };
        }

        // Huỷ tài liệu: giữ một bản ở lượt mới nhất còn chứa tệp để phục hồi khi cần, xoá hẳn ở mọi lượt cũ hơn và gỡ tên khỏi manifest của
        // lượt đó; lượt lỗi chưa có manifest thì xoá hết vì không phục hồi từ lượt đó được. Tệp .bak không sửa được, chỉ hết theo chu kỳ giữ.
        // Lỗi kho thì ném. Trả số tệp còn giữ ở bộ thứ hai
        public async Task<int> RemoveObjectsExceptLatestAsync(IReadOnlyCollection<string> keys, string prefix)
        {
            _logger.LogInformation($"{nameof(RemoveObjectsExceptLatestAsync)} keyCount={keys.Count}, prefix={prefix}");
            var keySet = keys.ToHashSet(StringComparer.Ordinal);
            var runs = _khoDbContext.BackupRuns.AsNoTracking()
                .Where(r => r.Status != BackupConst.STATUS_RUNNING && r.PurgedDate == null && r.BackupPrefix != null)
                .OrderByDescending(r => r.StartedDate).ThenByDescending(r => r.Id)
                .Select(r => new { r.Id, r.BackupPrefix, r.ManifestKey }).ToList();
            var keptKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var run in runs)
            {
                if (run.ManifestKey == null)
                {
                    foreach (var key in keySet)
                    {
                        await _backupStorageExternal.DeleteAsync(run.BackupPrefix + key);
                    }
                    await _backupStorageExternal.DeleteByPrefixAsync(run.BackupPrefix + prefix);
                    continue;
                }
                if (!_manifests.TryGetValue(run.Id, out var manifest))
                {
                    manifest = JsonSerializer.Deserialize<BackupManifestDto>(await _backupStorageExternal.DownloadAsync(run.ManifestKey))!;
                    _manifests[run.Id] = manifest;
                }
                // Duyệt lượt từ mới đến cũ nên lần đầu gặp một tệp là lượt mới nhất chứa nó
                var removed = manifest.Objects.Where(o => (keySet.Contains(o.Key) || o.Key.StartsWith(prefix, StringComparison.Ordinal)) && !keptKeys.Add(o.Key))
                    .ToList();
                if (removed.Count == 0)
                {
                    continue;
                }
                foreach (var item in removed)
                {
                    await _backupStorageExternal.DeleteAsync(run.BackupPrefix + item.Key);
                }
                var remaining = manifest.Objects.Except(removed).ToList();
                var updated = new BackupManifestDto
                {
                    RunId = manifest.RunId,
                    Kind = manifest.Kind,
                    BaseRunId = manifest.BaseRunId,
                    StartedDate = manifest.StartedDate,
                    DatabaseFileKey = manifest.DatabaseFileKey,
                    DatabaseBytes = manifest.DatabaseBytes,
                    Objects = remaining,
                };
                await using (var stream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(updated)))
                {
                    await _backupStorageExternal.UploadAsync(stream, run.ManifestKey, BackupConst.MANIFEST_CONTENT_TYPE);
                }
                _manifests[run.Id] = updated;
            }
            return keptKeys.Count;
        }

        // Có lượt Đang chạy còn nhịp sống: bộ lọc khoá ghi dùng (lượt mất nhịp sống quá hạn coi như đã dừng)
        public bool IsWriteLocked()
        {
            var cutoff = GetVietnamTime().AddMinutes(-BackupConst.HEARTBEAT_TIMEOUT_MINUTES);
            return _khoDbContext.BackupRuns.Any(r => r.Status == BackupConst.STATUS_RUNNING && (r.HeartbeatDate ?? r.StartedDate) >= cutoff);
        }

        // Danh sách lượt, lọc loại / trạng thái / khoảng ngày bắt đầu, mới → cũ
        public PagingResult<ViewBackupRunDto> FindRunPaging(FindPagingBackupRunDto dto)
        {
            _logger.LogInformation($"{nameof(FindRunPaging)} dto={JsonSerializer.Serialize(dto)}");
            RecoverInterrupted();
            var toDate = dto.ToDate?.Date.AddDays(1);
            var query = _khoDbContext.BackupRuns
                .Where(r => (dto.Kind == null || r.Kind == dto.Kind) && (dto.Status == null || r.Status == dto.Status)
                    && (dto.Purged == null || (r.PurgedDate != null) == dto.Purged)
                    && (dto.FromDate == null || r.StartedDate >= dto.FromDate.Value.Date) && (toDate == null || r.StartedDate < toDate))
                .OrderByDescending(r => r.Id);
            var items = ToViews(query.Paging(dto).ToList());
            return new PagingResult<ViewBackupRunDto> { Items = items, TotalItems = query.Count() };
        }

        // Chi tiết một lượt
        public ViewBackupRunDto FindRun(int runId)
        {
            _logger.LogInformation($"{nameof(FindRun)} runId={runId}");
            return ToViews([GetRun(runId)]).First();
        }

        // Tệp lỗi của lượt Không đạt (Đ30.3d): so lại manifest với bộ thứ hai. Lượt đã dọn tệp thì không so được, chỉ còn ghi chú kiểm
        public async Task<PagingResult<BackupRunFileErrorDto>> FindRunFileErrors(int runId, BaseRequestPagingDto dto)
        {
            _logger.LogInformation($"{nameof(FindRunFileErrors)} runId={runId}, dto={JsonSerializer.Serialize(dto)}");
            var run = GetRun(runId);
            if (run.Status != BackupConst.STATUS_NOT_PASSED || run.PurgedDate != null || run.ManifestKey == null)
            {
                return new PagingResult<BackupRunFileErrorDto> { Items = [], TotalItems = 0 };
            }
            var manifest = JsonSerializer.Deserialize<BackupManifestDto>(await _backupStorageExternal.DownloadAsync(run.ManifestKey))!;
            var errors = FindFileErrors(run, manifest, await ListRunObjectsAsync(run));
            return new PagingResult<BackupRunFileErrorDto> { Items = errors.AsQueryable().Paging(dto).ToList(), TotalItems = errors.Count };
        }

        // Link tải tệp .bak của lượt để phục hồi CSDL bằng SQL Server ngoài hệ thống (Đ31)
        public BackupFileUrlDto FindDatabaseFileUrl(int runId)
        {
            _logger.LogInformation($"{nameof(FindDatabaseFileUrl)} runId={runId}, userId={getCurrentUserId()}");
            var run = GetRun(runId);
            if (run.DatabaseFileKey == null || run.Status is BackupConst.STATUS_RUNNING or BackupConst.STATUS_ERROR)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorNoDatabaseFile);
            }
            if (run.PurgedDate != null)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunPurged);
            }
            var fileName = Path.GetFileName(run.DatabaseFileKey);
            return new BackupFileUrlDto
            {
                FileName = fileName,
                Url = _backupStorageExternal.GetTemporaryUrl(run.DatabaseFileKey, fileName, TimeSpan.FromMinutes(BackupConst.FILE_URL_LIFETIME_MINUTES)),
            };
        }

        // Viên chức nhập địa điểm, giải pháp / đề xuất khắc phục, kết quả của biên bản; lượt đã chạy xong mới nhập
        public void UpdateRunReport(int runId, UpdateBackupRunReportDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateRunReport)} runId={runId}, dto={JsonSerializer.Serialize(dto)}");
            var run = GetRun(runId);
            if (run.Status == BackupConst.STATUS_RUNNING)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunNotFinished);
            }
            var location = StringUtils.TrimToNull(dto.Location);
            var proposedFix = StringUtils.TrimToNull(dto.ProposedFix);
            var result = StringUtils.TrimToNull(dto.Result);
            if (location?.Length > BackupConst.SHORT_TEXT_MAX_LENGTH || proposedFix?.Length > BackupConst.TEXT_MAX_LENGTH || result?.Length > BackupConst.TEXT_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorInvalidInput);
            }
            var old = new { run.Location, run.ProposedFix, run.Result };
            run.Location = location;
            run.ProposedFix = proposedFix;
            run.Result = result;
            run.ModifiedBy = getCurrentUserId();
            run.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_BACKUP, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(BackupConst.AUDIT_REPORT_FORMAT, run.Id),
                old, new { run.Location, run.ProposedFix, run.Result });
            _khoDbContext.SaveChanges();
        }

        // Nhật ký sao lưu (PL VII mẫu 02): mỗi lượt bắt đầu trong khoảng ngày một dòng
        public ExportFileDto ExportLog(DateTime fromDate, DateTime toDate)
        {
            _logger.LogInformation($"{nameof(ExportLog)} fromDate={fromDate:O}, toDate={toDate:O}");
            return new ExportFileDto
            {
                FileName = String.Format(BackupConst.LOG_FILE_NAME_FORMAT, FormatFileDate(fromDate), FormatFileDate(toDate)),
                ContentType = ArchiveConst.PDF_MIME_TYPE,
                Content = RenderLog(fromDate, toDate),
            };
        }

        // Biên bản sao lưu một lượt (PL VII mẫu 03): số liệu từ lượt + phần viên chức nhập
        public ExportFileDto ExportRunReport(int runId)
        {
            _logger.LogInformation($"{nameof(ExportRunReport)} runId={runId}");
            return new ExportFileDto
            {
                FileName = String.Format(BackupConst.RUN_REPORT_FILE_NAME_FORMAT, runId),
                ContentType = ArchiveConst.PDF_MIME_TYPE,
                Content = RenderRunReport(GetRun(runId)),
            };
        }

        // Báo cáo kiểm hệ thống sao lưu mỗi quý (Đ30.2): các lượt và sự cố của quý, lưu trữ tự gửi cơ quan quản lý ngoài hệ thống
        public ExportFileDto ExportQuarterReport(int year, int quarter)
        {
            _logger.LogInformation($"{nameof(ExportQuarterReport)} year={year}, quarter={quarter}");
            if (quarter < BackupConst.QUARTER_MIN || quarter > BackupConst.QUARTER_MAX || year < BackupConst.YEAR_MIN || year > BackupConst.YEAR_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorInvalidInput);
            }
            var from = new DateTime(year, (quarter - 1) * BackupConst.MONTHS_PER_QUARTER + 1, 1);
            var to = from.AddMonths(BackupConst.MONTHS_PER_QUARTER);
            var runs = _khoDbContext.BackupRuns.Where(r => r.StartedDate >= from && r.StartedDate < to).OrderBy(r => r.StartedDate).ThenBy(r => r.Id).ToList();
            var incidents = _khoDbContext.BackupIncidents.Where(i => i.OccurredDate >= from && i.OccurredDate < to).OrderBy(i => i.OccurredDate).ThenBy(i => i.Id).ToList();
            var rows = runs.Select(r => (IReadOnlyList<string>)new[]
            {
                BackupConst.QUARTER_ROW_RUN,
                r.Id.ToString(CultureInfo.InvariantCulture),
                FormatRange(r.StartedDate, r.FinishedDate),
                $"{BackupConst.KIND_NAMES[r.Kind]} ({BackupConst.TRIGGER_NAMES[r.Trigger]})",
                BackupConst.STATUS_NAMES[r.Status],
                r.ObjectCount.ToString(CultureInfo.InvariantCulture),
                FormatBytes(r.TotalBytes + (r.DatabaseBytes ?? 0)),
                r.ErrorText ?? (r.Status == BackupConst.STATUS_PASSED ? String.Empty : r.CheckNote ?? String.Empty),
                String.Join(BackupConst.NOTE_SEPARATOR, new[] { r.ProposedFix, r.Result }.Where(v => !String.IsNullOrEmpty(v))),
            }).Concat(incidents.Select(i => (IReadOnlyList<string>)new[]
            {
                BackupConst.QUARTER_ROW_INCIDENT,
                i.Id.ToString(CultureInfo.InvariantCulture),
                FormatDateTime(i.OccurredDate),
                BackupConst.CAUSE_NAMES[i.CauseType],
                BackupConst.INCIDENT_STATUS_NAMES[i.Status],
                i.RestoredFileCount.ToString(CultureInfo.InvariantCulture),
                String.Empty,
                i.Description,
                String.Join(BackupConst.NOTE_SEPARATOR, new[] { i.CheckResult, i.Result }.Where(v => !String.IsNullOrEmpty(v))),
            })).ToList();
            var fileName = String.Format(BackupConst.QUARTER_FILE_NAME_FORMAT, year, quarter);
            var file = _excelExternal.CreateTable(fileName, BackupConst.QUARTER_SHEET_NAME, BackupConst.QUARTER_HEADERS, rows);
            file.FileName = fileName;
            return file;
        }

        // Hồ sơ quá trình sao lưu (Đ30.3h): ZIP nhật ký + biên bản các lượt đã chạy xong + biên bản sự cố trong khoảng ngày
        public ExportFileDto CreateProcessZip(DateTime fromDate, DateTime toDate)
        {
            _logger.LogInformation($"{nameof(CreateProcessZip)} fromDate={fromDate:O}, toDate={toDate:O}");
            var (from, to) = ToRange(fromDate, toDate);
            using var buffer = new MemoryStream();
            using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true))
            {
                AddEntry(archive, String.Format(BackupConst.LOG_FILE_NAME_FORMAT, FormatFileDate(fromDate), FormatFileDate(toDate)), RenderLog(fromDate, toDate));
                foreach (var run in _khoDbContext.BackupRuns.Where(r => r.StartedDate >= from && r.StartedDate < to && r.Status != BackupConst.STATUS_RUNNING)
                    .OrderBy(r => r.Id).ToList())
                {
                    AddEntry(archive, String.Format(BackupConst.RUN_REPORT_FILE_NAME_FORMAT, run.Id), RenderRunReport(run));
                }
                foreach (var incidentId in _khoDbContext.BackupIncidents.Where(i => i.OccurredDate >= from && i.OccurredDate < to).OrderBy(i => i.Id).Select(i => i.Id).ToList())
                {
                    AddEntry(archive, String.Format(BackupConst.INCIDENT_REPORT_FILE_NAME_FORMAT, incidentId), _backupIncidentService.ExportReport(incidentId).Content);
                }
            }
            return new ExportFileDto
            {
                FileName = String.Format(BackupConst.PROCESS_ZIP_FILE_NAME_FORMAT, FormatFileDate(fromDate), FormatFileDate(toDate)),
                ContentType = BackupConst.ZIP_CONTENT_TYPE,
                Content = buffer.ToArray(),
            };
        }

        // Loại thật của lượt: Gia tăng mà lượt Đầy đủ gần nhất không Đạt / đã dọn / chưa có thì nâng thành Đầy đủ tháng (bản DIFFERENTIAL cần bản FULL
        // Đạt làm nền); job tháng nâng thành loại 3 khi lượt loại 3 Đạt gần nhất đã quá 3 năm hoặc chưa có
        private BackupRun CreateRun(int kind, int trigger, string? userId)
        {
            RecoverInterrupted();
            if (_khoDbContext.BackupRuns.Any(r => r.Status == BackupConst.STATUS_RUNNING))
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunning);
            }
            var now = GetVietnamTime();
            int? baseRunId = null;
            if (kind == BackupConst.KIND_INCREMENTAL)
            {
                var latestFull = _khoDbContext.BackupRuns
                    .Where(r => r.Kind != BackupConst.KIND_INCREMENTAL && r.Status != BackupConst.STATUS_RUNNING)
                    .OrderByDescending(r => r.StartedDate).ThenByDescending(r => r.Id).FirstOrDefault();
                if (latestFull == null || latestFull.Status != BackupConst.STATUS_PASSED || latestFull.PurgedDate != null)
                {
                    kind = BackupConst.KIND_MONTHLY_FULL;
                }
                else
                {
                    baseRunId = _khoDbContext.BackupRuns.Where(r => r.Status == BackupConst.STATUS_PASSED && r.PurgedDate == null)
                        .OrderByDescending(r => r.StartedDate).ThenByDescending(r => r.Id).Select(r => (int?)r.Id).First();
                }
            }
            if (kind == BackupConst.KIND_MONTHLY_FULL && trigger == BackupConst.TRIGGER_JOB)
            {
                var lastThreeYear = _khoDbContext.BackupRuns.Where(r => r.Kind == BackupConst.KIND_THREE_YEAR_FULL && r.Status == BackupConst.STATUS_PASSED)
                    .Max(r => (DateTime?)r.StartedDate);
                if (lastThreeYear == null || lastThreeYear < now.AddYears(-BackupConst.THREE_YEAR_FULL_YEARS))
                {
                    kind = BackupConst.KIND_THREE_YEAR_FULL;
                }
            }
            var run = new BackupRun
            {
                Kind = kind,
                Trigger = trigger,
                Status = BackupConst.STATUS_RUNNING,
                StartedDate = now,
                HeartbeatDate = now,
                BaseRunId = baseRunId,
                StorageMediumId = _backupSettings.StorageMediumId,
                BackupPrefix = String.Format(CultureInfo.InvariantCulture, BackupConst.PREFIX_FORMAT, now, kind),
                CreatedBy = userId,
            };
            _khoDbContext.BackupRuns.Add(run);
            try
            {
                _khoDbContext.SaveChanges();
            }
            // Hai yêu cầu cùng lúc: unique index chỉ cho một lượt Đang chạy
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation })
            {
                _khoDbContext.Entry(run).State = EntityState.Detached;
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunning);
            }
            return run;
        }

        private void CheckConfig()
        {
            if (!_backupStorageExternal.IsConfigured)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorSecondaryNotConfigured);
            }
            var path = StringUtils.TrimToNull(_backupSettings.DatabaseBackupPath);
            if (path == null || (!_backupSettings.ReadDatabaseBackupViaSql && !Directory.Exists(path)))
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorDatabasePathInvalid);
            }
        }

        // BACKUP DATABASE (FULL cho loại 2 / 3, DIFFERENTIAL cho loại 1) WITH CHECKSUM vào thư mục cấu hình, RESTORE VERIFYONLY, đưa lên bộ thứ hai rồi
        // xoá bản tạm. Lệnh chạy trên kết nối riêng để nhịp sống vẫn ghi được trong lúc sao lưu lâu. Trả lỗi VERIFYONLY (null là đạt)
        private async Task<string?> BackupDatabaseAsync(BackupRun run, BackupRunProgressDto reporter)
        {
            await reporter.ReportAsync(1, BackupConst.PROGRESS_DATABASE);
            var connectionString = _khoDbContext.Database.GetConnectionString()!;
            var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
            var fileName = String.Format(CultureInfo.InvariantCulture, BackupConst.DATABASE_FILE_NAME_FORMAT, databaseName, run.StartedDate, run.Kind);
            var backupFolder = StringUtils.TrimToNull(_backupSettings.DatabaseBackupPath)!;
            var localPath = Path.Combine(_backupSettings.ReadDatabaseBackupViaSql ? Path.GetTempPath() : backupFolder, fileName);
            // Máy SQL Server có thể chạy Linux nên không ghép đường dẫn bằng Path.Combine của máy chạy API
            var serverPath = _backupSettings.ReadDatabaseBackupViaSql
                ? $"{backupFolder.TrimEnd('/')}/{String.Format(BackupConst.REMOTE_DATABASE_FILE_NAME_FORMAT, databaseName)}"
                : localPath;
            try
            {
                var sql = run.Kind == BackupConst.KIND_INCREMENTAL ? BackupConst.SQL_BACKUP_DIFFERENTIAL : BackupConst.SQL_BACKUP_FULL;
                await ExecuteSqlAsync(connectionString, sql, databaseName, serverPath, reporter);
                if (_backupSettings.ReadDatabaseBackupViaSql)
                {
                    await reporter.KeepAliveAsync(DownloadDatabaseBackupAsync(connectionString, serverPath, localPath));
                }
                if (!File.Exists(localPath))
                {
                    throw new UserFriendlyException(ErrorCodes.BackupErrorDatabasePathInvalid);
                }
                string? verifyError = null;
                try
                {
                    await ExecuteSqlAsync(connectionString, BackupConst.SQL_VERIFY, databaseName, serverPath, reporter);
                }
                catch (SqlException ex)
                {
                    verifyError = ex.Message;
                }
                run.DatabaseFileKey = run.BackupPrefix + BackupConst.DATABASE_FOLDER + fileName;
                run.DatabaseBytes = new FileInfo(localPath).Length;
                await using (var file = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read, StorageCopyBufferBytes, FileOptions.Asynchronous))
                {
                    await reporter.KeepAliveAsync(_backupStorageExternal.UploadAsync(file, run.DatabaseFileKey, BackupConst.DATABASE_CONTENT_TYPE));
                }
                return verifyError;
            }
            finally
            {
                try
                {
                    if (File.Exists(localPath))
                    {
                        File.Delete(localPath);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(BackupDatabaseAsync)} delete path={localPath}");
                }
            }
        }

        private const int StorageCopyBufferBytes = kho.be.shared.Constants.Storage.StorageConst.COPY_BUFFER_BYTES;

        private static async Task ExecuteSqlAsync(string connectionString, string sql, string databaseName, string path, BackupRunProgressDto reporter)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(sql, connection) { CommandTimeout = BackupConst.SQL_COMMAND_TIMEOUT_SECONDS };
            command.Parameters.AddWithValue(BackupConst.SQL_PARAM_DATABASE, databaseName);
            command.Parameters.AddWithValue(BackupConst.SQL_PARAM_PATH, path);
            await reporter.KeepAliveAsync(command.ExecuteNonQueryAsync());
        }

        private static async Task DownloadDatabaseBackupAsync(string connectionString, string serverPath, string localPath)
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new SqlCommand(BackupConst.SQL_READ_FILE, connection) { CommandTimeout = BackupConst.SQL_COMMAND_TIMEOUT_SECONDS };
            command.Parameters.AddWithValue(BackupConst.SQL_PARAM_PATH, serverPath);
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess);
            if (!await reader.ReadAsync())
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorDatabasePathInvalid);
            }
            await using var source = reader.GetStream(0);
            await using var target = new FileStream(localPath, FileMode.Create, FileAccess.Write, FileShare.None, StorageCopyBufferBytes, FileOptions.Asynchronous);
            await source.CopyToAsync(target);
        }

        // Tệp đang có của lượt trên bộ thứ hai: key đầy đủ → dung lượng
        private async Task<Dictionary<string, long>> ListRunObjectsAsync(BackupRun run)
        {
            var listed = new Dictionary<string, long>();
            await foreach (var item in _backupStorageExternal.ListAsync(run.BackupPrefix!))
            {
                listed[item.Key] = item.Size;
            }
            return listed;
        }

        private static List<BackupRunFileErrorDto> FindFileErrors(BackupRun run, BackupManifestDto manifest, Dictionary<string, long> listed)
        {
            var errors = new List<BackupRunFileErrorDto>();
            foreach (var item in manifest.Objects)
            {
                var exists = listed.TryGetValue(run.BackupPrefix + item.Key, out var size);
                if (exists && size == item.Size)
                {
                    continue;
                }
                var kind = exists ? BackupConst.FILE_ERROR_SIZE : BackupConst.FILE_ERROR_MISSING;
                errors.Add(new BackupRunFileErrorDto
                {
                    ObjectKey = item.Key,
                    PrimarySize = item.Size,
                    SecondarySize = exists ? size : null,
                    Kind = kind,
                    KindName = BackupConst.FILE_ERROR_NAMES[kind],
                });
            }
            return errors;
        }

        // Chốt Lỗi bằng câu lệnh riêng: không phụ thuộc thay đổi dở trên DbContext của lượt
        private void MarkError(int runId, string message)
        {
            var now = GetVietnamTime();
            var text = StringUtils.Truncate(message, BackupConst.TEXT_MAX_LENGTH);
            _khoDbContext.BackupRuns.Where(r => r.Id == runId && r.Status == BackupConst.STATUS_RUNNING)
                .ExecuteUpdate(u => u.SetProperty(r => r.Status, BackupConst.STATUS_ERROR)
                    .SetProperty(r => r.ErrorText, text)
                    .SetProperty(r => r.FinishedDate, now)
                    .SetProperty(r => r.HeartbeatDate, now));
        }

        private async Task NotifyAsync(string type, int runId, string body)
        {
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = type,
                RefType = BackupConst.REF_TYPE_RUN,
                RefId = runId.ToString(CultureInfo.InvariantCulture),
                UserIds = _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_BACKUP_UPDATE),
                IncludeAdmins = true,
                Body = body,
            });
        }

        private BackupRun GetRun(int runId) =>
            _khoDbContext.BackupRuns.FirstOrDefault(r => r.Id == runId) ?? throw new UserFriendlyException(ErrorCodes.BackupErrorRunNotFound);

        private static BackupRunResultDto ToResult(BackupRun run) =>
            new() { RunId = run.Id, Status = run.Status, ObjectCount = run.ObjectCount, TotalBytes = run.TotalBytes };

        private List<ViewBackupRunDto> ToViews(List<BackupRun> runs)
        {
            var names = FindUserNames(_khoDbContext, runs.Select(r => r.CreatedBy));
            var mediumIds = runs.Where(r => r.StorageMediumId != null).Select(r => r.StorageMediumId!.Value).Distinct().ToList();
            var media = _khoDbContext.StorageMedia.IgnoreQueryFilters().Where(m => mediumIds.Contains(m.Id)).ToDictionary(m => m.Id, m => m.Code);
            return runs.Select(r => new ViewBackupRunDto
            {
                Id = r.Id,
                Kind = r.Kind,
                KindName = BackupConst.KIND_NAMES[r.Kind],
                Trigger = r.Trigger,
                TriggerName = BackupConst.TRIGGER_NAMES[r.Trigger],
                Status = r.Status,
                StatusName = BackupConst.STATUS_NAMES[r.Status],
                BackgroundTaskId = r.BackgroundTaskId,
                StartedDate = r.StartedDate,
                FinishedDate = r.FinishedDate,
                ObjectCount = r.ObjectCount,
                TotalBytes = r.TotalBytes,
                DatabaseBytes = r.DatabaseBytes,
                HasDatabaseFile = r.DatabaseFileKey != null && r.PurgedDate == null && r.Status is not (BackupConst.STATUS_RUNNING or BackupConst.STATUS_ERROR),
                DatabaseFileName = r.DatabaseFileKey != null ? Path.GetFileName(r.DatabaseFileKey) : null,
                DatabaseVerified = r.Status == BackupConst.STATUS_PASSED ? true
                    : r.Status == BackupConst.STATUS_NOT_PASSED ? r.CheckNote?.Contains(BackupConst.CHECK_DATABASE_MISSING) != true
                        && r.CheckNote?.Contains(String.Format(BackupConst.CHECK_VERIFY_FAILED_FORMAT, String.Empty)) != true
                    : null,
                Bucket = StringUtils.TrimToNull(_backupSettings.Secondary.Bucket),
                BackupPrefix = r.BackupPrefix,
                BaseRunId = r.BaseRunId,
                StorageMediumId = r.StorageMediumId,
                StorageMediumCode = r.StorageMediumId != null ? media.GetValueOrDefault(r.StorageMediumId.Value) : null,
                CheckNote = r.CheckNote,
                ErrorText = r.ErrorText,
                ProposedFix = r.ProposedFix,
                Location = r.Location,
                Result = r.Result,
                PurgedDate = r.PurgedDate,
                CreatedBy = r.CreatedBy,
                CreatedByName = GetUserName(names, r.CreatedBy),
            }).ToList();
        }

        private byte[] RenderLog(DateTime fromDate, DateTime toDate)
        {
            var (from, to) = ToRange(fromDate, toDate);
            var runs = ToViews(_khoDbContext.BackupRuns.Where(r => r.StartedDate >= from && r.StartedDate < to).OrderBy(r => r.StartedDate).ThenBy(r => r.Id).ToList());
            var rows = runs.Select((r, i) => new[]
            {
                (i + 1).ToString(CultureInfo.InvariantCulture),
                String.Format(BackupConst.LOG_CONTENT_FORMAT, r.KindName, r.TriggerName, r.ObjectCount, FormatBytes(r.TotalBytes),
                    FormatBytes(r.DatabaseBytes), r.StatusName),
                FormatRange(r.StartedDate, r.FinishedDate),
                r.BackupPrefix ?? BackupConst.EMPTY_TEXT,
                r.StorageMediumCode ?? BackupConst.EMPTY_TEXT,
                r.CreatedByName,
            }).ToList();
            return _formTemplateService.Render(FormTemplateConst.CODE_PL7_02, new Dictionary<string, object?> { [BackupConst.LOG_TABLE_FIELD] = rows });
        }

        private byte[] RenderRunReport(BackupRun entity)
        {
            if (entity.Status == BackupConst.STATUS_RUNNING)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunNotFinished);
            }
            var run = ToViews([entity]).First();
            var databaseFile = entity.DatabaseFileKey != null ? Path.GetFileName(entity.DatabaseFileKey) : BackupConst.EMPTY_TEXT;
            var data = new Dictionary<string, object?>
            {
                ["ThoiGian"] = FormatRange(run.StartedDate, run.FinishedDate),
                ["DiaDiem"] = OrEmptyText(run.Location),
                ["NguoiSaoLuu"] = run.CreatedByName,
                ["MaPhuongTienCu"] = String.Format(BackupConst.REPORT_PRIMARY_FORMAT, _s3Settings.Bucket),
                ["MaPhuongTienMoi"] = run.StorageMediumCode ?? BackupConst.EMPTY_TEXT,
                ["PhuongThucSaoLuu"] = $"{run.KindName} ({run.TriggerName})",
                ["TenCoSoDuLieu"] = databaseFile,
                ["NoiDungSaoLuu"] = String.Format(BackupConst.REPORT_CONTENT_FORMAT, run.ObjectCount, databaseFile),
                ["DungLuongSaoLuu"] = String.Format(BackupConst.REPORT_SIZE_FORMAT, FormatBytes(run.TotalBytes), FormatBytes(run.DatabaseBytes)),
                ["LoiSaoLuu"] = OrEmptyText(run.ErrorText ?? (run.Status == BackupConst.STATUS_PASSED ? BackupConst.NO_ERROR : run.CheckNote)),
                ["GiaiPhapKhacPhuc"] = OrEmptyText(run.ProposedFix),
                ["KetQua"] = run.Result ?? run.StatusName,
            };
            return _formTemplateService.Render(FormTemplateConst.CODE_PL7_03, data);
        }

        private static (DateTime From, DateTime To) ToRange(DateTime fromDate, DateTime toDate)
        {
            if (fromDate.Date > toDate.Date)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorDateRangeInvalid);
            }
            return (fromDate.Date, toDate.Date.AddDays(1));
        }

        private static void AddEntry(ZipArchive archive, string name, byte[] content)
        {
            using var entry = archive.CreateEntry(name, CompressionLevel.Optimal).Open();
            entry.Write(content);
        }


        // Định dạng dùng chung của nhật ký / biên bản sao lưu, sự cố và lịch sử hồ sơ
        internal static string FormatBytes(long? bytes)
        {
            if (bytes == null)
            {
                return BackupConst.EMPTY_TEXT;
            }
            double value = bytes.Value;
            var unit = 0;
            while (value >= 1024 && unit < BackupConst.BYTE_UNITS.Length - 1)
            {
                value /= 1024;
                unit++;
            }
            return String.Format(CultureInfo.InvariantCulture, "{0:0.##} {1}", value, BackupConst.BYTE_UNITS[unit]);
        }

        internal static string FormatDateTime(DateTime? date)
        {
            return date?.ToString(BackupConst.DATE_TIME_FORMAT, CultureInfo.InvariantCulture) ?? BackupConst.EMPTY_TEXT;
        }

        internal static string FormatRange(DateTime? from, DateTime? to)
        {
            return String.Format(BackupConst.TIME_RANGE_FORMAT, FormatDateTime(from), FormatDateTime(to));
        }

        internal static string FormatFileDate(DateTime date)
        {
            return date.ToString(BackupConst.FILE_DATE_FORMAT, CultureInfo.InvariantCulture);
        }

        // Ô biểu mẫu bỏ trống in "{{TenTruong}}" (cho màn sửa mẫu) nên biên bản thật in dấu gạch thay chỗ trống
        internal static string OrEmptyText(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? BackupConst.EMPTY_TEXT : value;
        }

        // Họ tên (trống thì tên đăng nhập) theo Id; Id không thấy (job, tài khoản đã xoá cứng) trả "Hệ thống"
        internal static Dictionary<string, string> FindUserNames(KhoDbContext khoDbContext, IEnumerable<string?> userIds)
        {
            var ids = userIds.Where(id => !String.IsNullOrEmpty(id)).Select(id => id!).Distinct().ToList();
            return khoDbContext.Users.Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.FullName, u.UserName }).ToList()
                .ToDictionary(u => u.Id, u => String.IsNullOrEmpty(u.FullName) ? u.UserName ?? String.Empty : u.FullName);
        }

        internal static string GetUserName(Dictionary<string, string> names, string? userId)
        {
            return userId != null && names.TryGetValue(userId, out var name) ? name : BackupConst.SYSTEM_NAME;
        }
    }
}
