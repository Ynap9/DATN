using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.Backup;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;
using kho.be.shared.Utils;

namespace kho.be.applications.Module.Archive.Implements
{
    // Sự cố và phục hồi (TT05 Đ31, PL VII mẫu 04): ghi sự cố, gợi ý lượt Đạt gần nhất trước sự cố, phục hồi TỆP từ bộ thứ hai (kiểm SHA-256 trước khi
    // ghi về kho file chính), ghi lại phục hồi CSDL làm bằng SQL Server ngoài hệ thống, xuất biên bản
    public class BackupIncidentService : BaseService, IBackupIncidentService
    {
        private readonly IBackupStorageExternal _backupStorageExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IFormTemplateService _formTemplateService;

        public BackupIncidentService(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackupIncidentService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IBackupStorageExternal backupStorageExternal, IBackgroundTaskService backgroundTaskService,
            IPreservationEventService preservationEventService, IFormTemplateService formTemplateService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backupStorageExternal = backupStorageExternal;
            _backgroundTaskService = backgroundTaskService;
            _preservationEventService = preservationEventService;
            _formTemplateService = formTemplateService;
        }

        // Ghi sự cố: thời điểm, nguyên nhân, mô tả, biện pháp cách ly, phạm vi (Đ31.1–31.3)
        public int Create(SaveBackupIncidentDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            var incident = new BackupIncident { Status = BackupConst.INCIDENT_STATUS_NEW };
            Apply(incident, dto);
            _khoDbContext.BackupIncidents.Add(incident);
            _khoDbContext.SaveChanges();
            AddAuditLog(AuditLogConstants.ACTION_BACKUP_INCIDENT, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(BackupConst.AUDIT_INCIDENT_CREATE_FORMAT, incident.Id), null, dto);
            _khoDbContext.SaveChanges();
            return incident.Id;
        }

        // Sửa thông tin sự cố và kết quả kiểm lại / kết quả xử lý; đang phục hồi tệp thì chưa sửa được
        public void Update(int incidentId, SaveBackupIncidentDto dto)
        {
            _logger.LogInformation($"{nameof(Update)} incidentId={incidentId}, dto={JsonSerializer.Serialize(dto)}");
            var incident = GetIncident(incidentId);
            if (incident.Status == BackupConst.INCIDENT_STATUS_RESTORING)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorIncidentRestoring);
            }
            var old = new { incident.OccurredDate, incident.CauseType, incident.Description, incident.Isolation, incident.Scope, incident.Device, incident.CheckResult, incident.Result };
            Apply(incident, dto);
            AddAuditLog(AuditLogConstants.ACTION_BACKUP_INCIDENT, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(BackupConst.AUDIT_INCIDENT_UPDATE_FORMAT, incident.Id), old, dto);
            _khoDbContext.SaveChanges();
        }

        // Danh sách sự cố, lọc trạng thái / khoảng ngày xảy ra, mới → cũ
        public PagingResult<ViewBackupIncidentDto> FindPaging(FindPagingBackupIncidentDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var toDate = dto.ToDate?.Date.AddDays(1);
            var query = _khoDbContext.BackupIncidents
                .Where(i => (dto.Status == null || i.Status == dto.Status)
                    && (dto.Unrestored != true || i.Status != BackupConst.INCIDENT_STATUS_RESTORED)
                    && (dto.FromDate == null || i.OccurredDate >= dto.FromDate.Value.Date) && (toDate == null || i.OccurredDate < toDate)
                    && (String.IsNullOrEmpty(dto.Keyword) || i.Description.Contains(dto.Keyword)))
                .OrderByDescending(i => i.Id);
            return new PagingResult<ViewBackupIncidentDto> { Items = ToViews(query.Paging(dto).ToList(), false), TotalItems = query.Count() };
        }

        // Chi tiết sự cố kèm kết quả từng tệp phục hồi
        public ViewBackupIncidentDto FindById(int incidentId)
        {
            _logger.LogInformation($"{nameof(FindById)} incidentId={incidentId}");
            var view = ToViews([GetIncident(incidentId)], true).First();
            var dossierIds = (view.RestoreFiles ?? []).Where(f => f.DossierId != null).Select(f => f.DossierId!.Value).Distinct().ToList();
            var codes = _khoDbContext.ArchiveDossiers.IgnoreQueryFilters().Where(d => dossierIds.Contains(d.Id)).ToDictionary(d => d.Id, d => d.FileCode);
            view.RestoreDossiers = view.RestoreFiles?.GroupBy(f => f.DossierId).Select(g => new BackupRestoreDossierDto
            {
                DossierId = g.Key,
                FileCode = g.Key != null ? codes.GetValueOrDefault(g.Key.Value) : null,
                FileCount = g.Count(),
                RestoredCount = g.Count(f => f.Result == BackupConst.RESTORE_RESULT_OK),
                FailedCount = g.Count(f => f.Result is not (BackupConst.RESTORE_RESULT_OK or BackupConst.RESTORE_RESULT_PENDING)),
            }).OrderBy(d => d.FileCode == null).ThenBy(d => d.FileCode, StringComparer.Ordinal).ToList();
            return view;
        }

        // Đ31.4: lượt Đạt gần nhất, còn tệp, bắt đầu TRƯỚC thời điểm sự cố; không có thì null
        public ViewBackupRunDto? SuggestRestoreRun(int incidentId)
        {
            _logger.LogInformation($"{nameof(SuggestRestoreRun)} incidentId={incidentId}");
            var incident = GetIncident(incidentId);
            var run = _khoDbContext.BackupRuns
                .Where(r => r.Status == BackupConst.STATUS_PASSED && r.PurgedDate == null && r.StartedDate < incident.OccurredDate)
                .OrderByDescending(r => r.StartedDate).ThenByDescending(r => r.Id).FirstOrDefault();
            if (run == null)
            {
                return null;
            }
            return new ViewBackupRunDto
            {
                Id = run.Id,
                Kind = run.Kind,
                KindName = BackupConst.KIND_NAMES[run.Kind],
                Trigger = run.Trigger,
                TriggerName = BackupConst.TRIGGER_NAMES[run.Trigger],
                Status = run.Status,
                StatusName = BackupConst.STATUS_NAMES[run.Status],
                StartedDate = run.StartedDate,
                FinishedDate = run.FinishedDate,
                ObjectCount = run.ObjectCount,
                TotalBytes = run.TotalBytes,
                DatabaseBytes = run.DatabaseBytes,
                HasDatabaseFile = run.DatabaseFileKey != null && run.PurgedDate == null,
                BackupPrefix = run.BackupPrefix,
                BaseRunId = run.BaseRunId,
                PurgedDate = run.PurgedDate,
            };
        }

        // Phục hồi tệp (Đ31.4–31.5) bằng tác vụ nền: lượt phải Đạt, còn tệp, trước sự cố; không chạy khi đang sao lưu hoặc sự cố đang phục hồi
        public int RestoreFiles(int incidentId, RestoreBackupFilesDto dto)
        {
            _logger.LogInformation($"{nameof(RestoreFiles)} incidentId={incidentId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var existingTaskId = _khoDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == currentUserId && t.RequestId == dto.RequestId && t.Kind == BackgroundTaskConst.KIND_BACKUP_RESTORE)
                .Select(t => (int?)t.Id).FirstOrDefault();
            if (existingTaskId != null)
            {
                return existingTaskId.Value;
            }
            var incident = GetIncident(incidentId);
            if (incident.Status == BackupConst.INCIDENT_STATUS_RESTORING)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorIncidentRestoring);
            }
            if (_khoDbContext.BackupRuns.Any(r => r.Status == BackupConst.STATUS_RUNNING))
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunning);
            }
            if (!_backupStorageExternal.IsConfigured)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorSecondaryNotConfigured);
            }
            // Lượt dùng phục hồi: Đạt, còn tệp, bắt đầu trước thời điểm sự cố
            var run = _khoDbContext.BackupRuns.FirstOrDefault(r => r.Id == dto.RunId) ?? throw new UserFriendlyException(ErrorCodes.BackupErrorRunNotFound);
            if (run.Status != BackupConst.STATUS_PASSED)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunNotPassed);
            }
            if (run.PurgedDate != null)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunPurged);
            }
            if (run.StartedDate >= incident.OccurredDate)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorRunAfterIncident);
            }
            var dossierIds = dto.DossierIds?.Distinct().ToList();
            if (dossierIds != null)
            {
                if (dossierIds.Count == 0 || _khoDbContext.ArchiveDossiers.Count(d => dossierIds.Contains(d.Id)) != dossierIds.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.BackupErrorInvalidInput);
                }
                if (_khoDbContext.ArchiveDossiers.Any(d => dossierIds.Contains(d.Id) && d.Status == ArchiveConst.STATUS_DESTROYED))
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorDossierDestroyed);
                }
            }
            incident.RestoreRunId = run.Id;
            // Xoá kết quả lần trước: job ghi dần bằng câu lệnh riêng, còn bản cũ trong DbContext thì kết quả cuối giống lần trước sẽ không được lưu
            incident.RestoreDetailJson = null;
            incident.Status = BackupConst.INCIDENT_STATUS_RESTORING;
            incident.ModifiedBy = currentUserId;
            incident.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_BACKUP_INCIDENT, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(BackupConst.AUDIT_RESTORE_FORMAT, incident.Id, run.Id), null, new { RunId = run.Id, DossierIds = dossierIds });
            _khoDbContext.SaveChanges();
            try
            {
                incident.BackgroundTaskId = _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_BACKUP_RESTORE, BackupConst.REF_TYPE_INCIDENT,
                    incident.Id.ToString(CultureInfo.InvariantCulture), dto.RequestId,
                    new BackupRestoreParametersDto { IncidentId = incident.Id, RunId = run.Id, DossierIds = dossierIds }, BackupConst.EXCLUSIVE_KEY_RESTORE);
                _khoDbContext.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(RestoreFiles)} incidentId={incident.Id}");
                incident.Status = BackupConst.INCIDENT_STATUS_ERROR;
                _khoDbContext.SaveChanges();
                throw;
            }
            return incident.BackgroundTaskId.Value;
        }

        // Chép tệp từ bộ thứ hai về kho file chính: tìm tệp trong lượt chọn rồi lần ngược các lượt nền (lượt Gia tăng chỉ chứa tệp thay đổi), kiểm
        // SHA-256 với ArchiveDocument.Sha256 (tệp khác so với manifest) trước khi ghi; lệch thì giữ nguyên tệp đang có. Ghi kết quả từng tệp + PREMIS replication
        public async Task<BackupRestoreResultDto> RestoreFromJob(BackupRestoreParametersDto parameters, string? userId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(RestoreFromJob)} incidentId={parameters.IncidentId}, runId={parameters.RunId}");
            var incident = GetIncident(parameters.IncidentId);
            if (incident.Status != BackupConst.INCIDENT_STATUS_RESTORING)
            {
                return new BackupRestoreResultDto { IncidentId = incident.Id, RestoredFileCount = incident.RestoredFileCount, FailedFileCount = incident.FailedFileCount };
            }
            var sources = await LoadChainAsync(parameters.RunId);

            // Tệp cần phục hồi: mọi tệp văn bản + gói AIP của hồ sơ chọn, hoặc mọi tệp có trong chuỗi lượt
            var documents = parameters.DossierIds != null
                ? _khoDbContext.ArchiveDocuments.Where(d => parameters.DossierIds.Contains(d.DossierId)).Select(d => new { d.ObjectKey, d.DossierId, d.Sha256 }).ToList()
                : _khoDbContext.ArchiveDocuments.Select(d => new { d.ObjectKey, d.DossierId, d.Sha256 }).ToList();
            var aips = _khoDbContext.ArchiveDossiers
                .Where(d => d.AipObjectKey != null && (parameters.DossierIds == null || parameters.DossierIds.Contains(d.Id)))
                .Select(d => new { Key = d.AipObjectKey!, d.Id }).ToList();
            var targets = new Dictionary<string, (int? DossierId, string? Sha256)>();
            foreach (var document in documents.Where(d => !String.IsNullOrEmpty(d.ObjectKey)))
            {
                targets.TryAdd(document.ObjectKey, (document.DossierId, document.Sha256));
            }
            foreach (var aip in aips)
            {
                targets.TryAdd(aip.Key, (aip.Id, null));
            }
            if (parameters.DossierIds == null)
            {
                // Cả lượt: tệp không thuộc văn bản / AIP nào (văn bản gốc, tệp kèm…) cũng chép, kiểm theo manifest
                targets = targets.Where(t => sources.ContainsKey(t.Key)).ToDictionary(t => t.Key, t => t.Value);
                foreach (var key in sources.Keys)
                {
                    targets.TryAdd(key, (null, null));
                }
            }

            var files = targets.OrderBy(t => t.Key, StringComparer.Ordinal).Select(t => new BackupRestoreFileDto
            {
                ObjectKey = t.Key,
                DossierId = t.Value.DossierId,
                Result = BackupConst.RESTORE_RESULT_PENDING,
                ResultName = BackupConst.RESTORE_RESULT_NAMES[BackupConst.RESTORE_RESULT_PENDING],
            }).ToList();
            // Chọn hồ sơ thì ghi dần kết quả để màn hiện tiến độ từng hồ sơ; cả lượt quá nhiều tệp nên chỉ ghi khi xong
            var savedAt = DateTime.UtcNow;
            SaveRestoreDetail(incident.Id, parameters.DossierIds != null ? files : null);
            var index = 0;
            foreach (var file in files)
            {
                var key = file.ObjectKey;
                var target = targets[key];
                if (!sources.TryGetValue(key, out var source))
                {
                    file.Result = BackupConst.RESTORE_RESULT_MISSING;
                }
                else
                {
                    file.SourceRunId = source.RunId;
                    try
                    {
                        var copied = await _backupStorageExternal.CopyToPrimaryAsync(source.Prefix + key, key, target.Sha256 ?? source.Sha256);
                        file.Sha256 = copied.Sha256;
                        file.Result = copied.Written ? BackupConst.RESTORE_RESULT_OK : BackupConst.RESTORE_RESULT_MISMATCH;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"{nameof(RestoreFromJob)} incidentId={incident.Id}, key={key}");
                        file.Result = BackupConst.RESTORE_RESULT_ERROR;
                    }
                }
                file.ResultName = BackupConst.RESTORE_RESULT_NAMES[file.Result];
                index++;
                if (parameters.DossierIds != null && DateTime.UtcNow - savedAt >= TimeSpan.FromSeconds(BackupConst.RESTORE_SAVE_INTERVAL_SECONDS))
                {
                    SaveRestoreDetail(incident.Id, files);
                    savedAt = DateTime.UtcNow;
                }
                await progress.ReportAsync(index * 100 / targets.Count, String.Format(BackupConst.PROGRESS_RESTORE_FORMAT, index, targets.Count));
            }

            foreach (var group in files.Where(f => f.DossierId != null).GroupBy(f => f.DossierId!.Value))
            {
                var restored = group.Count(f => f.Result == BackupConst.RESTORE_RESULT_OK);
                _preservationEventService.Add(group.Key, PreservationEventConst.OBJECT_DOSSIER, group.Key, PreservationEventConst.TYPE_REPLICATION,
                    String.Format(BackupConst.REPLICATION_DETAIL_FORMAT, restored, parameters.RunId, incident.Id),
                    restored == group.Count() ? PreservationEventConst.OUTCOME_SUCCESS : PreservationEventConst.OUTCOME_FAILURE, userId);
            }
            var counts = files.GroupBy(f => f.Result).ToDictionary(g => g.Key, g => g.Count());
            incident.RestoredFileCount = counts.GetValueOrDefault(BackupConst.RESTORE_RESULT_OK);
            incident.FailedFileCount = files.Count - incident.RestoredFileCount;
            incident.RestoredBy = userId;
            incident.RestoredDate = GetVietnamTime();
            incident.RestoreDetailJson = JsonSerializer.Serialize(files);
            incident.CheckResult = String.Format(BackupConst.RESTORE_CHECK_FORMAT, incident.RestoredFileCount, counts.GetValueOrDefault(BackupConst.RESTORE_RESULT_MISMATCH),
                counts.GetValueOrDefault(BackupConst.RESTORE_RESULT_MISSING), counts.GetValueOrDefault(BackupConst.RESTORE_RESULT_ERROR));
            incident.Status = incident.FailedFileCount == 0 ? BackupConst.INCIDENT_STATUS_RESTORED : BackupConst.INCIDENT_STATUS_ERROR;
            incident.ModifiedBy = userId;
            incident.ModifiedDate = incident.RestoredDate;
            _khoDbContext.SaveChanges();
            return new BackupRestoreResultDto { IncidentId = incident.Id, RestoredFileCount = incident.RestoredFileCount, FailedFileCount = incident.FailedFileCount };
        }

        // Tác vụ phục hồi chốt Lỗi (kể cả watchdog) mà sự cố còn Đang phục hồi thì chốt Lỗi
        public void FailInterrupted(int incidentId)
        {
            _logger.LogInformation($"{nameof(FailInterrupted)} incidentId={incidentId}");
            var now = GetVietnamTime();
            _khoDbContext.BackupIncidents.Where(i => i.Id == incidentId && i.Status == BackupConst.INCIDENT_STATUS_RESTORING)
                .ExecuteUpdate(u => u.SetProperty(i => i.Status, BackupConst.INCIDENT_STATUS_ERROR)
                    .SetProperty(i => i.CheckResult, BackupConst.RESTORE_ERROR_INTERRUPTED)
                    .SetProperty(i => i.ModifiedDate, now));
        }

        // Ghi phục hồi CSDL làm bằng SQL Server ngoài hệ thống: người ghi, ngày, kết quả. Sự cố Mới ghi (không cần phục hồi tệp) thành Đã phục hồi
        public void RecordDatabaseRestore(int incidentId, RecordDatabaseRestoreDto dto)
        {
            _logger.LogInformation($"{nameof(RecordDatabaseRestore)} incidentId={incidentId}, dto={JsonSerializer.Serialize(dto)}");
            var incident = GetIncident(incidentId);
            var result = StringUtils.TrimToNull(dto.Result);
            if (result == null || result.Length > BackupConst.TEXT_MAX_LENGTH || dto.RestoredDate == default || dto.RestoredDate > GetVietnamTime().AddDays(1))
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorInvalidInput);
            }
            var old = new { incident.DatabaseRestoredBy, incident.DatabaseRestoredDate, incident.DatabaseRestoreResult, incident.Status };
            if (incident.Status == BackupConst.INCIDENT_STATUS_NEW)
            {
                incident.Status = BackupConst.INCIDENT_STATUS_RESTORED;
            }
            incident.DatabaseRestoredBy = getCurrentUserId();
            incident.DatabaseRestoredDate = dto.RestoredDate;
            incident.DatabaseRestoreResult = result;
            incident.ModifiedBy = incident.DatabaseRestoredBy;
            incident.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_BACKUP_INCIDENT, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(BackupConst.AUDIT_DATABASE_RESTORE_FORMAT, incident.Id), old,
                new { incident.DatabaseRestoredBy, incident.DatabaseRestoredDate, incident.DatabaseRestoreResult, incident.Status });
            _khoDbContext.SaveChanges();
        }

        // Biên bản xử lý sự cố và phục hồi (PL VII mẫu 04)
        public ExportFileDto ExportReport(int incidentId)
        {
            _logger.LogInformation($"{nameof(ExportReport)} incidentId={incidentId}");
            var incident = FindById(incidentId);
            var run = incident.RestoreRunId != null ? _khoDbContext.BackupRuns.IgnoreQueryFilters().FirstOrDefault(r => r.Id == incident.RestoreRunId) : null;
            var failed = (incident.RestoreFiles ?? []).Where(f => f.Result != BackupConst.RESTORE_RESULT_OK).ToList();
            var rows = new List<string[]>
            {
                new[]
                {
                    "1", BackupConst.INCIDENT_FILE_ROW,
                    incident.RestoredFileCount > 0 ? String.Format(BackupConst.FILE_COUNT_FORMAT, incident.RestoredFileCount) : String.Empty,
                    incident.FailedFileCount > 0 ? String.Format(BackupConst.FILE_COUNT_FORMAT, incident.FailedFileCount) : String.Empty,
                    incident.CheckResult ?? String.Empty,
                },
                new[]
                {
                    // Kết quả phục hồi CSDL là chữ tự do (không biết Bình thường / Lỗi) nên ghi vào cột ghi chú kèm ngày
                    "2", BackupConst.INCIDENT_DATABASE_ROW, String.Empty, String.Empty,
                    incident.DatabaseRestoredDate == null ? String.Empty
                        : String.Format(BackupConst.INCIDENT_DATABASE_NOTE_FORMAT, BackupService.FormatDateTime(incident.DatabaseRestoredDate), incident.DatabaseRestoreResult),
                },
            };
            var restorers = new[] { incident.RestoredByName, incident.DatabaseRestoredByName }.Where(n => !String.IsNullOrEmpty(n)).Distinct();
            var data = new Dictionary<string, object?>
            {
                ["ThoiGian"] = BackupService.FormatRange(incident.OccurredDate, incident.RestoredDate ?? incident.DatabaseRestoredDate),
                ["NguoiPhucHoi"] = BackupService.OrEmptyText(String.Join(BackupConst.LIST_SEPARATOR, restorers)),
                ["LyDoPhucHoi"] = String.Format(BackupConst.INCIDENT_REASON_FORMAT, incident.CauseTypeName, incident.Description),
                ["DiaChiThietBi"] = BackupService.OrEmptyText(incident.Device),
                ["TenTepPhucHoi"] = run == null ? BackupConst.EMPTY_TEXT
                    : String.Format(BackupConst.INCIDENT_FILE_FORMAT, run.Id, BackupService.FormatDateTime(run.StartedDate), run.BackupPrefix),
                ["NoiDungPhucHoi"] = rows,
                ["LoiPhucHoi"] = failed.Count == 0 ? BackupConst.NO_ERROR
                    : String.Join(BackupConst.NOTE_SEPARATOR, failed.Take(BackupConst.CHECK_LIST_LIMIT).Select(f => String.Format(BackupConst.FAILED_FILE_FORMAT, f.ObjectKey, f.ResultName))),
                ["KetQua"] = incident.Result ?? incident.StatusName,
            };
            return new ExportFileDto
            {
                FileName = String.Format(BackupConst.INCIDENT_REPORT_FILE_NAME_FORMAT, incident.Id),
                ContentType = ArchiveConst.PDF_MIME_TYPE,
                Content = _formTemplateService.Render(FormTemplateConst.CODE_PL7_04, data),
            };
        }

        private void Apply(BackupIncident incident, SaveBackupIncidentDto dto)
        {
            var description = StringUtils.TrimToNull(dto.Description);
            var isolation = StringUtils.TrimToNull(dto.Isolation);
            var scope = StringUtils.TrimToNull(dto.Scope);
            var device = StringUtils.TrimToNull(dto.Device);
            var checkResult = StringUtils.TrimToNull(dto.CheckResult);
            var result = StringUtils.TrimToNull(dto.Result);
            if (description == null || !BackupConst.CAUSE_NAMES.ContainsKey(dto.CauseType) || dto.OccurredDate == default
                || dto.OccurredDate > GetVietnamTime().AddDays(1)
                || new[] { description, isolation, scope, checkResult, result }.Any(v => v?.Length > BackupConst.TEXT_MAX_LENGTH)
                || device?.Length > BackupConst.SHORT_TEXT_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorInvalidInput);
            }
            incident.OccurredDate = dto.OccurredDate;
            incident.CauseType = dto.CauseType;
            incident.Description = description;
            incident.Isolation = isolation;
            incident.Scope = scope;
            incident.Device = device;
            incident.CheckResult = checkResult;
            incident.Result = result;
            if (incident.Id != 0)
            {
                incident.ModifiedBy = getCurrentUserId();
                incident.ModifiedDate = GetVietnamTime();
            }
            else
            {
                incident.CreatedBy = getCurrentUserId();
            }
        }

        // Tệp có trong lượt chọn và các lượt nền của nó tới lượt Đầy đủ: lượt mới hơn thắng (bản gần thời điểm sự cố nhất)
        private async Task<Dictionary<string, (int RunId, string Prefix, string Sha256)>> LoadChainAsync(int runId)
        {
            var sources = new Dictionary<string, (int RunId, string Prefix, string Sha256)>(StringComparer.Ordinal);
            int? currentId = runId;
            while (currentId != null)
            {
                var run = _khoDbContext.BackupRuns.FirstOrDefault(r => r.Id == currentId) ?? throw new UserFriendlyException(ErrorCodes.BackupErrorRunNotFound);
                if (run.PurgedDate != null || run.ManifestKey == null)
                {
                    throw new UserFriendlyException(ErrorCodes.BackupErrorRunPurged);
                }
                var manifest = JsonSerializer.Deserialize<BackupManifestDto>(await _backupStorageExternal.DownloadAsync(run.ManifestKey))!;
                foreach (var item in manifest.Objects)
                {
                    sources.TryAdd(item.Key, (run.Id, run.BackupPrefix!, item.Sha256));
                }
                currentId = run.Kind == BackupConst.KIND_INCREMENTAL ? run.BaseRunId : null;
            }
            return sources;
        }

        // Ghi bằng câu lệnh riêng: không đụng các trường khác của sự cố đang theo dõi trong DbContext
        private void SaveRestoreDetail(int incidentId, List<BackupRestoreFileDto>? files)
        {
            var json = files == null ? null : JsonSerializer.Serialize(files);
            _khoDbContext.BackupIncidents.Where(i => i.Id == incidentId && i.Status == BackupConst.INCIDENT_STATUS_RESTORING)
                .ExecuteUpdate(u => u.SetProperty(i => i.RestoreDetailJson, json));
        }

        private BackupIncident GetIncident(int incidentId) =>
            _khoDbContext.BackupIncidents.FirstOrDefault(i => i.Id == incidentId) ?? throw new UserFriendlyException(ErrorCodes.BackupErrorIncidentNotFound);

        private List<ViewBackupIncidentDto> ToViews(List<BackupIncident> incidents, bool withFiles)
        {
            var names = BackupService.FindUserNames(_khoDbContext, incidents.SelectMany(i => new[] { i.CreatedBy, i.RestoredBy, i.DatabaseRestoredBy }));
            var runIds = incidents.Where(i => i.RestoreRunId != null).Select(i => i.RestoreRunId!.Value).Distinct().ToList();
            var runs = _khoDbContext.BackupRuns.IgnoreQueryFilters().Where(r => runIds.Contains(r.Id)).ToDictionary(r => r.Id, r => r);
            return incidents.Select(i => new ViewBackupIncidentDto
            {
                Id = i.Id,
                OccurredDate = i.OccurredDate,
                CauseType = i.CauseType,
                CauseTypeName = BackupConst.CAUSE_NAMES[i.CauseType],
                Description = i.Description,
                Isolation = i.Isolation,
                Scope = i.Scope,
                Device = i.Device,
                RestoreRunId = i.RestoreRunId,
                RestoreRunName = i.RestoreRunId != null && runs.TryGetValue(i.RestoreRunId.Value, out var run)
                    ? String.Format(BackupConst.INCIDENT_FILE_FORMAT, run.Id, BackupService.FormatDateTime(run.StartedDate), BackupConst.KIND_NAMES[run.Kind]) : null,
                BackgroundTaskId = i.BackgroundTaskId,
                RestoredByName = i.RestoredDate != null ? BackupService.GetUserName(names, i.RestoredBy) : null,
                RestoredDate = i.RestoredDate,
                RestoredFileCount = i.RestoredFileCount,
                FailedFileCount = i.FailedFileCount,
                CheckResult = i.CheckResult,
                Result = i.Result,
                DatabaseRestoredByName = i.DatabaseRestoredBy != null ? BackupService.GetUserName(names, i.DatabaseRestoredBy) : null,
                DatabaseRestoredDate = i.DatabaseRestoredDate,
                DatabaseRestoreResult = i.DatabaseRestoreResult,
                Status = i.Status,
                StatusName = BackupConst.INCIDENT_STATUS_NAMES[i.Status],
                CreatedByName = BackupService.GetUserName(names, i.CreatedBy),
                CreatedDate = i.CreatedDate,
                RestoreFiles = withFiles && i.RestoreDetailJson != null ? JsonSerializer.Deserialize<List<BackupRestoreFileDto>>(i.RestoreDetailJson) : null,
            }).ToList();
        }
    }
}
