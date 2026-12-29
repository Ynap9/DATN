using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.DataReader;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Core.Dtos.Dashboard;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Core.Implements
{
    // Chỉ đọc bảng của các module; mỗi khối số liệu một truy vấn gộp ở SQL
    public class DashboardService : BaseService, IDashboardService
    {
        // Hồ sơ đã từng vào kho; Chờ duyệt / Chờ xử lý trùng / Không tiếp nhận thì chưa hoặc không vào
        private static readonly int[] ReceivedStatuses = [ArchiveConst.STATUS_ACTIVE, ArchiveConst.STATUS_DISPOSAL_REVIEW, ArchiveConst.STATUS_DESTROYED];

        private readonly IPermissionService _permissionService;
        private readonly IExcelExternal _excelExternal;
        private readonly IPackageConfigService _packageConfigService;

        public DashboardService(KhoDbContext khoDbContext, IMapper mapper, ILogger<DashboardService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService, IExcelExternal excelExternal, IPackageConfigService packageConfigService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _excelExternal = excelExternal;
            _packageConfigService = packageConfigService;
        }

        // Thẻ số liệu của kho tại thời điểm xem
        public DashboardSummaryDto FindSummary()
        {
            _logger.LogInformation(nameof(FindSummary));
            var dossiers = _khoDbContext.ArchiveDossiers.GroupBy(d => new { d.Status, d.Kind, d.PublishLevel })
                .Select(g => new { g.Key.Status, g.Key.Kind, g.Key.PublishLevel, Count = g.Count(), Pages = g.Sum(d => (long)d.NumberOfPage) })
                .ToList();
            var documents = (from x in _khoDbContext.ArchiveDocuments
                             join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                             where d.Status == ArchiveConst.STATUS_ACTIVE
                             group x by 1 into g
                             select new { Count = g.Count(), Size = g.Sum(x => x.FileSize) })
                            .FirstOrDefault();
            var active = dossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE).ToList();
            // Tên loại lưu mã theo bảng mã của cấu hình gói; giá trị ngoài bảng mã thì hiện nguyên
            var types = (from v in _khoDbContext.ArchiveDocumentDatas
                         join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                         join x in _khoDbContext.ArchiveDocuments on v.DocumentId equals x.Id
                         join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                         where f.Code == ArchiveConst.ELEMENT_TYPE_NAME && d.Status == ArchiveConst.STATUS_ACTIVE
                         group v by v.ShortValue into g
                         select new { Code = g.Key, Count = g.Count() })
                        .ToList();
            var typeNameGroup = _packageConfigService.GetVerifyConfig(PackageConst.SIP_HOSO, [PackageSchemaConst.METADATA_TEXT]).Schemas.First().Fields
                .FirstOrDefault(f => f.ElementName == ArchiveConst.ELEMENT_TYPE_NAME)?.CodeGroup;
            var typeNames = _packageConfigService.FindCodeNames(typeNameGroup != null ? [typeNameGroup] : []);
            return new DashboardSummaryDto
            {
                FondsCount = _khoDbContext.Fonds.Count(),
                DossierCount = active.Where(d => d.Kind == ArchiveConst.KIND_DOSSIER).Sum(d => d.Count),
                PackageCount = active.Where(d => d.Kind == ArchiveConst.KIND_PACKAGE).Sum(d => d.Count),
                DocumentCount = documents?.Count ?? 0,
                PageCount = active.Sum(d => d.Pages),
                TotalSize = documents?.Size ?? 0,
                DisposalReviewCount = dossiers.Where(d => d.Status == ArchiveConst.STATUS_DISPOSAL_REVIEW).Sum(d => d.Count),
                DestroyedCount = dossiers.Where(d => d.Status == ArchiveConst.STATUS_DESTROYED).Sum(d => d.Count),
                PublishLevels = PublishConst.LEVEL_NAMES.Select(l => new DashboardPublishLevelCountDto
                {
                    Level = l.Key,
                    LevelName = l.Value,
                    Count = active.Where(d => d.PublishLevel == l.Key).Sum(d => d.Count),
                }).ToList(),
                DocumentTypes = types
                    .GroupBy(t => _packageConfigService.FindCodeName(typeNames, typeNameGroup, t.Code) ?? t.Code)
                    .Select(g => new DashboardDocumentTypeCountDto { TypeName = g.Key, Count = g.Sum(t => t.Count) })
                    .OrderByDescending(t => t.Count).ThenBy(t => t.TypeName)
                    .ToList(),
            };
        }

        // Việc cần chú ý: chỉ khối có việc và người xem mở được màn đích
        public List<DashboardAttentionDto> FindAttention()
        {
            _logger.LogInformation(nameof(FindAttention));
            var currentUserId = getCurrentUserId();
            var types = DashboardConst.ATTENTION_PERMISSIONS
                .Where(p => _permissionService.HasAnyPermission(currentUserId, p.Value))
                .Select(p => p.Key)
                .ToHashSet();
            var today = GetVietnamTime().Date;
            var items = new List<DashboardAttentionDto>();
            void Add(int type, int count, int? refId = null)
            {
                if (count > 0)
                {
                    items.Add(new DashboardAttentionDto { Type = type, TypeName = DashboardConst.ATTENTION_NAMES[type], Count = count, RefId = refId });
                }
            }

            if (types.Contains(DashboardConst.ATTENTION_REGISTRATION_OVERDUE))
            {
                Add(DashboardConst.ATTENTION_REGISTRATION_OVERDUE, _khoDbContext.SubmissionRegistrations
                    .Count(r => r.Status == SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM && r.ResponseDeadline < today));
            }
            if (types.Contains(DashboardConst.ATTENTION_APPROVAL_OVERDUE))
            {
                Add(DashboardConst.ATTENTION_APPROVAL_OVERDUE, _khoDbContext.SubmissionRegistrations
                    .Count(r => r.Status == SubmissionConst.REGISTRATION_STATUS_PROPOSED && r.ApprovalDeadline < today));
            }
            // Hạn phê duyệt tính từ ngày tiếp nhận nên viên chức chưa trình cũng có thể đã quá hạn
            if (types.Contains(DashboardConst.ATTENTION_PROCESSING_OVERDUE))
            {
                Add(DashboardConst.ATTENTION_PROCESSING_OVERDUE, _khoDbContext.SubmissionRegistrations
                    .Count(r => r.Status == SubmissionConst.REGISTRATION_STATUS_PROCESSING && r.ApprovalDeadline < today));
            }
            if (types.Contains(DashboardConst.ATTENTION_REQUEST_OVERDUE))
            {
                Add(DashboardConst.ATTENTION_REQUEST_OVERDUE, _khoDbContext.UsageRequests
                    .Count(r => UsageRequestConst.OPEN_STATUSES.Contains(r.Status) && r.Deadline < today));
            }
            if (types.Contains(DashboardConst.ATTENTION_BACKUP_NOT_PASSED))
            {
                var lastRun = _khoDbContext.BackupRuns.Where(r => r.Status != BackupConst.STATUS_RUNNING)
                    .OrderByDescending(r => r.StartedDate).ThenByDescending(r => r.Id)
                    .Select(r => new { r.Id, r.Status })
                    .FirstOrDefault();
                Add(DashboardConst.ATTENTION_BACKUP_NOT_PASSED, lastRun != null && lastRun.Status != BackupConst.STATUS_PASSED ? 1 : 0, lastRun?.Id);
            }
            if (types.Contains(DashboardConst.ATTENTION_INTEGRITY_PENDING))
            {
                var runs = QueryPendingIntegrityErrors().GroupBy(e => 1)
                    .Select(g => new { Count = g.Select(e => e.RunId).Distinct().Count(), LastRunId = g.Max(e => e.RunId) })
                    .FirstOrDefault();
                Add(DashboardConst.ATTENTION_INTEGRITY_PENDING, runs?.Count ?? 0, runs?.LastRunId);
            }
            // Bốn khối chữ ký khớp bốn loại vào chuông cuối lượt kiểm, cùng một quyền, cùng số liệu của lượt kiểm hoàn thành gần nhất
            var signatureTaskId = types.Contains(DashboardConst.ATTENTION_SIGNATURE_REVOKED) ? FindLastSignatureTaskId(null, null) : null;
            if (signatureTaskId != null)
            {
                // Văn bản đã huỷ hoặc đã gia hạn / ký lại sau lượt kiểm thì không còn việc phải làm
                var counts = (from i in _khoDbContext.SignatureCheckItems
                              join x in _khoDbContext.ArchiveDocuments on i.DocumentId equals x.Id
                              join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                              where i.BackgroundTaskId == signatureTaskId
                                  && (i.Status == SignatureCheckConst.STATUS_REVOKED || i.Status == SignatureCheckConst.STATUS_INVALID
                                      || i.Status == SignatureCheckConst.STATUS_EXPIRED || i.Status == SignatureCheckConst.STATUS_EXPIRING)
                                  && d.Status != ArchiveConst.STATUS_DESTROYED
                                  && !_khoDbContext.ArchiveDocumentVersions.Any(v => v.DocumentId == i.DocumentId && v.CreatedDate > i.CheckedDate)
                              group i by i.Status into g
                              select new { Status = g.Key, Count = g.Count() })
                             .ToDictionary(g => g.Status, g => g.Count);
                Add(DashboardConst.ATTENTION_SIGNATURE_REVOKED, counts.GetValueOrDefault(SignatureCheckConst.STATUS_REVOKED), signatureTaskId);
                Add(DashboardConst.ATTENTION_SIGNATURE_INVALID, counts.GetValueOrDefault(SignatureCheckConst.STATUS_INVALID), signatureTaskId);
                Add(DashboardConst.ATTENTION_SIGNATURE_EXPIRED, counts.GetValueOrDefault(SignatureCheckConst.STATUS_EXPIRED), signatureTaskId);
                Add(DashboardConst.ATTENTION_SIGNATURE_EXPIRING, counts.GetValueOrDefault(SignatureCheckConst.STATUS_EXPIRING), signatureTaskId);
            }
            return items;
        }

        // Hoạt động và tỷ lệ đúng hạn trong kỳ (mặc định 30 ngày gần nhất)
        public DashboardActivityDto FindActivity(DashboardPeriodDto dto)
        {
            _logger.LogInformation($"{nameof(FindActivity)} dto={JsonSerializer.Serialize(dto)}");
            var (start, end) = ToPeriod(dto);
            var received = CountReceivedDossiers(start, end);
            var requests = CountRequests(start, end);
            var backups = _khoDbContext.BackupRuns.Where(r => r.StartedDate >= start && r.StartedDate < end)
                .GroupBy(r => r.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToDictionary(g => g.Status, g => g.Count);
            var integrity = _khoDbContext.IntegrityCheckRuns.Where(r => r.StartedDate >= start && r.StartedDate < end)
                .GroupBy(r => 1).Select(g => new { Count = g.Count(), ErrorCount = g.Count(r => r.ErrorCount > 0) }).FirstOrDefault();
            var signatureTaskId = FindLastSignatureTaskId(start, end);
            return new DashboardActivityDto
            {
                FromDate = start,
                ToDate = end.AddDays(-1),
                CompletedRegistrationCount = CountCompletedRegistrations(start, end),
                ReceivedDossierCount = received.Where(r => r.Kind == ArchiveConst.KIND_DOSSIER).Sum(r => r.Count),
                ReceivedPackageCount = received.Where(r => r.Kind == ArchiveConst.KIND_PACKAGE).Sum(r => r.Count),
                Requests = UsageRequestConst.KIND_NAMES.Select(k => new DashboardRequestCountDto
                {
                    Kind = k.Key,
                    KindName = k.Value,
                    Total = requests.Where(r => r.Key.Kind == k.Key).Sum(r => r.Value),
                    OpenCount = UsageRequestConst.OPEN_STATUSES.Sum(s => requests.GetValueOrDefault((k.Key, s))),
                    DoneCount = requests.GetValueOrDefault((k.Key, UsageRequestConst.STATUS_DONE)),
                    RejectedCount = requests.GetValueOrDefault((k.Key, UsageRequestConst.STATUS_REJECTED)),
                    CancelledCount = requests.GetValueOrDefault((k.Key, UsageRequestConst.STATUS_CANCELLED)),
                }).ToList(),
                ReceivedDays = received.GroupBy(r => new { r.Date, r.Kind })
                    .Select(g => new DashboardDayCountDto { Date = g.Key.Date, Kind = g.Key.Kind, Count = g.Sum(r => r.Count) })
                    .OrderBy(d => d.Date).ToList(),
                RequestDays = _khoDbContext.UsageRequests.Where(r => r.ReceivedDate >= start && r.ReceivedDate < end)
                    .GroupBy(r => new { r.ReceivedDate.Date, r.Kind })
                    .Select(g => new DashboardDayCountDto { Date = g.Key.Date, Kind = g.Key.Kind, Count = g.Count() })
                    .AsEnumerable().OrderBy(d => d.Date).ToList(),
                NewReaderCount = _khoDbContext.Readers.Count(r => r.Status == ReaderConst.STATUS_APPROVED && r.ReviewedDate >= start && r.ReviewedDate < end),
                BackupPassedCount = backups.GetValueOrDefault(BackupConst.STATUS_PASSED),
                BackupNotPassedCount = backups.GetValueOrDefault(BackupConst.STATUS_NOT_PASSED) + backups.GetValueOrDefault(BackupConst.STATUS_ERROR),
                IntegrityRunCount = integrity?.Count ?? 0,
                IntegrityErrorRunCount = integrity?.ErrorCount ?? 0,
                SignatureExpiringCount = signatureTaskId == null ? null : _khoDbContext.SignatureCheckItems
                    .Count(i => i.BackgroundTaskId == signatureTaskId && i.Status == SignatureCheckConst.STATUS_EXPIRING),
                RegistrationOnTime = FindRegistrationOnTime(start, end),
                RequestOnTime = FindRequestOnTime(start, end),
            };
        }

        // Báo cáo thống kê theo kỳ: một tệp Excel nhiều sheet, khoảng ngày tối đa 1 năm
        public ExportFileDto ExportStatistics(DashboardPeriodDto dto)
        {
            _logger.LogInformation($"{nameof(ExportStatistics)} dto={JsonSerializer.Serialize(dto)}");
            var (start, end) = ToPeriod(dto);
            var lastDate = end.AddDays(-1);
            if (lastDate.AddYears(-DashboardConst.EXPORT_MAX_YEARS) > start)
            {
                throw new UserFriendlyException(ErrorCodes.DashboardErrorPeriodTooLong);
            }
            var received = CountReceivedDossiers(start, end);

            // Số liệu quá khứ không được lưu nên các cột tài liệu là hiện trạng lúc xuất, riêng cột cuối tính trong kỳ
            var fonds = _khoDbContext.Fonds.OrderBy(f => f.Code).Select(f => new { f.Id, f.Code, f.Name }).ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => d.Status == ArchiveConst.STATUS_ACTIVE)
                .GroupBy(d => new { d.FondsId, d.Kind })
                .Select(g => new { g.Key.FondsId, g.Key.Kind, Count = g.Count(), Pages = g.Sum(d => (long)d.NumberOfPage) })
                .ToList().ToLookup(g => g.FondsId);
            var documents = (from x in _khoDbContext.ArchiveDocuments
                             join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                             where d.Status == ArchiveConst.STATUS_ACTIVE
                             group x by d.FondsId into g
                             select new { FondsId = g.Key, Count = g.Count(), Size = g.Sum(x => x.FileSize) })
                            .ToDictionary(g => g.FondsId);
            var receivedByFonds = received.ToLookup(r => r.FondsId);
            var values = fonds.Select(f => new
            {
                f.Code,
                f.Name,
                Dossiers = dossiers[f.Id].Where(d => d.Kind == ArchiveConst.KIND_DOSSIER).Sum(d => d.Count),
                Packages = dossiers[f.Id].Where(d => d.Kind == ArchiveConst.KIND_PACKAGE).Sum(d => d.Count),
                Documents = documents.GetValueOrDefault(f.Id)?.Count ?? 0,
                Pages = dossiers[f.Id].Sum(d => d.Pages),
                Size = documents.GetValueOrDefault(f.Id)?.Size ?? 0,
                Received = receivedByFonds[f.Id].Sum(r => r.Count),
            }).ToList();
            var archiveRows = values.Select(v => (IReadOnlyList<object>)[v.Code, v.Name, v.Dossiers, v.Packages, v.Documents, v.Pages, ToMegabytes(v.Size), v.Received]).ToList();
            archiveRows.Add([DashboardConst.TOTAL_NAME, String.Empty, values.Sum(v => v.Dossiers), values.Sum(v => v.Packages), values.Sum(v => v.Documents),
                values.Sum(v => v.Pages), ToMegabytes(values.Sum(v => v.Size)), values.Sum(v => v.Received)]);
            var archiveSheet = new ExcelSheetDto
            {
                SheetName = DashboardConst.SHEET_ARCHIVE,
                Title = String.Format(DashboardConst.ARCHIVE_TITLE_FORMAT, FormatDateTime(GetVietnamTime()), FormatDate(start), FormatDate(end.AddDays(-1))),
                Sections = [new ExcelSectionDto { Headers = DashboardConst.ARCHIVE_HEADERS, Rows = archiveRows }],
            };

            var statuses = _khoDbContext.SubmissionRegistrations.Where(r => r.FirstSubmittedDate >= start && r.FirstSubmittedDate < end)
                .GroupBy(r => r.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToDictionary(g => g.Status, g => g.Count);
            var submissionSheet = new ExcelSheetDto
            {
                SheetName = DashboardConst.SHEET_SUBMISSION,
                Title = FormatPeriod(start, end),
                Sections =
                [
                    new ExcelSectionDto
                    {
                        Headers = [DashboardConst.COLUMN_CONTENT, DashboardConst.COLUMN_COUNT],
                        Rows =
                        [
                            [DashboardConst.ROW_REGISTRATION_RECEIVED, statuses.Values.Sum()],
                            [DashboardConst.ROW_REGISTRATION_COMPLETED, CountCompletedRegistrations(start, end)],
                            [DashboardConst.ROW_DOSSIER_RECEIVED, received.Where(r => r.Kind == ArchiveConst.KIND_DOSSIER).Sum(r => r.Count)],
                            [DashboardConst.ROW_PACKAGE_RECEIVED, received.Where(r => r.Kind == ArchiveConst.KIND_PACKAGE).Sum(r => r.Count)],
                        ],
                    },
                    // Nháp chưa gửi nên không có trong số đăng ký gửi trong kỳ
                    BuildNameCountSection(DashboardConst.TITLE_REGISTRATION_STATUS,
                        SubmissionConst.REGISTRATION_STATUS_NAMES.Where(s => s.Key != SubmissionConst.REGISTRATION_STATUS_DRAFT), statuses),
                    BuildOnTimeSection(DashboardConst.TITLE_REGISTRATION_ON_TIME, FindRegistrationOnTime(start, end)),
                ],
            };

            var readers = _khoDbContext.Readers.Where(r => r.Status == ReaderConst.STATUS_APPROVED)
                .GroupBy(r => new { r.Nationality, r.OrganizationScope })
                .Select(g => new
                {
                    g.Key.Nationality,
                    g.Key.OrganizationScope,
                    Total = g.Count(),
                    NewCount = g.Count(r => r.ReviewedDate >= start && r.ReviewedDate < end),
                })
                .ToList();
            var readerRows = (from nationality in ReaderConst.NATIONALITY_NAMES
                              from organization in ReaderConst.ORGANIZATION_NAMES
                              let reader = readers.FirstOrDefault(r => r.Nationality == nationality.Key && r.OrganizationScope == organization.Key)
                              select (IReadOnlyList<object>)[nationality.Value, organization.Value, reader?.NewCount ?? 0, reader?.Total ?? 0])
                             .ToList();
            readerRows.Add([DashboardConst.TOTAL_NAME, String.Empty, readers.Sum(r => r.NewCount), readers.Sum(r => r.Total)]);
            var usageSheet = new ExcelSheetDto
            {
                SheetName = DashboardConst.SHEET_USAGE,
                Title = FormatPeriod(start, end),
                Sections =
                [
                    BuildCrossSection(DashboardConst.TITLE_REQUEST, DashboardConst.COLUMN_REQUEST_KIND, UsageRequestConst.KIND_NAMES,
                        UsageRequestConst.STATUS_NAMES, CountRequests(start, end)),
                    BuildOnTimeSection(DashboardConst.TITLE_REQUEST_ON_TIME, FindRequestOnTime(start, end)),
                    new ExcelSectionDto { Title = DashboardConst.TITLE_READER, Headers = DashboardConst.READER_HEADERS, Rows = readerRows },
                ],
            };

            var backups = _khoDbContext.BackupRuns.Where(r => r.StartedDate >= start && r.StartedDate < end)
                .GroupBy(r => new { r.Kind, r.Status }).Select(g => new { g.Key.Kind, g.Key.Status, Count = g.Count() })
                .ToDictionary(g => (g.Kind, g.Status), g => g.Count);
            var integrity = _khoDbContext.IntegrityCheckRuns.Where(r => r.StartedDate >= start && r.StartedDate < end).GroupBy(r => 1)
                .Select(g => new { Count = g.Count(), ErrorRuns = g.Count(r => r.ErrorCount > 0), Dossiers = g.Sum(r => r.DossierCount), Errors = g.Sum(r => r.ErrorCount) })
                .FirstOrDefault();
            var pendingErrors = (from e in QueryPendingIntegrityErrors()
                                 join r in _khoDbContext.IntegrityCheckRuns on e.RunId equals r.Id
                                 where r.StartedDate >= start && r.StartedDate < end
                                 select e.Id).Count();
            var signatureTasks = _khoDbContext.BackgroundTasks.Count(t => t.Kind == BackgroundTaskConst.KIND_SIGNATURE_CHECK && t.CreatedDate >= start && t.CreatedDate < end);
            var signatureTaskId = FindLastSignatureTaskId(start, end);
            var signatures = _khoDbContext.SignatureCheckItems.Where(i => i.BackgroundTaskId == signatureTaskId)
                .GroupBy(i => i.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToDictionary(g => g.Status, g => g.Count);
            var signatureDate = _khoDbContext.BackgroundTasks.Where(t => t.Id == signatureTaskId).Select(t => t.FinishedDate).FirstOrDefault();
            var incidents = _khoDbContext.BackupIncidents.Where(i => i.OccurredDate >= start && i.OccurredDate < end)
                .GroupBy(i => new { i.CauseType, i.Status }).Select(g => new { g.Key.CauseType, g.Key.Status, Count = g.Count() })
                .ToDictionary(g => (g.CauseType, g.Status), g => g.Count);
            var preservationSheet = new ExcelSheetDto
            {
                SheetName = DashboardConst.SHEET_PRESERVATION,
                Title = FormatPeriod(start, end),
                Sections =
                [
                    BuildCrossSection(DashboardConst.TITLE_BACKUP, DashboardConst.COLUMN_BACKUP_KIND, BackupConst.KIND_NAMES, BackupConst.STATUS_NAMES, backups),
                    new ExcelSectionDto
                    {
                        Title = DashboardConst.TITLE_INTEGRITY,
                        Headers = DashboardConst.INTEGRITY_HEADERS,
                        Rows = [[integrity?.Count ?? 0, integrity?.ErrorRuns ?? 0, integrity?.Dossiers ?? 0, integrity?.Errors ?? 0, pendingErrors]],
                    },
                    BuildNameCountSection(String.Format(DashboardConst.TITLE_SIGNATURE_FORMAT, signatureTasks,
                        signatureDate == null ? DashboardConst.EMPTY_TEXT : FormatDateTime(signatureDate.Value)), SignatureCheckConst.STATUS_NAMES, signatures),
                    BuildCrossSection(DashboardConst.TITLE_INCIDENT, DashboardConst.COLUMN_INCIDENT_CAUSE, BackupConst.CAUSE_NAMES,
                        BackupConst.INCIDENT_STATUS_NAMES, incidents),
                ],
            };

            var proposals = _khoDbContext.DisposalProposals.Where(p => p.CreatedDate >= start && p.CreatedDate < end)
                .GroupBy(p => p.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToDictionary(g => g.Status, g => g.Count);
            var executed = (from i in _khoDbContext.DisposalProposalItems
                            join l in _khoDbContext.DisposalListItems on i.ListItemId equals l.Id
                            where i.ExecuteStatus == DisposalProposalConst.EXECUTE_DESTROYED && i.ExecutedDate >= start && i.ExecutedDate < end
                            group i by l.Reason into g
                            select new { Reason = g.Key, Dossiers = g.Count(i => i.DocumentId == null), Documents = g.Count(i => i.DocumentId != null) })
                           .ToDictionary(g => g.Reason);
            var executedRows = DisposalConst.REASON_NAMES
                .Select(r => (IReadOnlyList<object>)[r.Value, executed.GetValueOrDefault(r.Key)?.Dossiers ?? 0, executed.GetValueOrDefault(r.Key)?.Documents ?? 0])
                .ToList();
            executedRows.Add([DashboardConst.TOTAL_NAME, executed.Values.Sum(e => e.Dossiers), executed.Values.Sum(e => e.Documents)]);
            var disposalSheet = new ExcelSheetDto
            {
                SheetName = DashboardConst.SHEET_DISPOSAL,
                Title = FormatPeriod(start, end),
                Sections =
                [
                    BuildNameCountSection(DashboardConst.TITLE_DISPOSAL_PROPOSAL, DisposalProposalConst.STATUS_NAMES, proposals),
                    new ExcelSectionDto { Title = DashboardConst.TITLE_DISPOSAL_EXECUTED, Headers = DashboardConst.DISPOSAL_EXECUTED_HEADERS, Rows = executedRows },
                ],
            };

            return _excelExternal.CreateWorkbook(String.Format(CultureInfo.InvariantCulture, DashboardConst.EXPORT_FILE_NAME_FORMAT, start, lastDate),
                [archiveSheet, submissionSheet, usageSheet, preservationSheet, disposalSheet]);
        }

        private int CountCompletedRegistrations(DateTime start, DateTime end)
        {
            return _khoDbContext.SubmissionRegistrations.Count(r => r.Status == SubmissionConst.REGISTRATION_STATUS_COMPLETED
                && r.ApprovedDate >= start && r.ApprovedDate < end);
        }

        // Hồ sơ vào kho trong kỳ theo ngày, phông và loại: thu nộp tính từ ngày phê duyệt đăng ký, nạp gói tính từ ngày nạp,
        // hồ sơ nạp gói phải chờ xử lý trùng thì tính từ ngày quyết tiếp nhận
        private List<DashboardReceivedCountDto> CountReceivedDossiers(DateTime start, DateTime end)
        {
            return (from x in (from d in _khoDbContext.ArchiveDossiers
                               join a in _khoDbContext.Accessions on d.AccessionId equals a.Id into accessions
                               from a in accessions.DefaultIfEmpty()
                               join r in _khoDbContext.SubmissionRegistrations on a.RegistrationId equals r.Id into registrations
                               from r in registrations.DefaultIfEmpty()
                               where ReceivedStatuses.Contains(d.Status)
                               select new { d.FondsId, d.Kind, ReceivedDate = r != null ? r.ApprovedDate : d.DecidedDate ?? d.CreatedDate })
                    where x.ReceivedDate >= start && x.ReceivedDate < end
                    group x by new { x.ReceivedDate!.Value.Date, x.FondsId, x.Kind } into g
                    select new { g.Key.Date, g.Key.FondsId, g.Key.Kind, Count = g.Count() })
                   .AsEnumerable()
                   .Select(g => new DashboardReceivedCountDto { Date = g.Date, FondsId = g.FondsId, Kind = g.Kind, Count = g.Count })
                   .ToList();
        }

        private Dictionary<(int Kind, int Status), int> CountRequests(DateTime start, DateTime end)
        {
            return _khoDbContext.UsageRequests.Where(r => r.ReceivedDate >= start && r.ReceivedDate < end)
                .GroupBy(r => new { r.Kind, r.Status })
                .Select(g => new { g.Key.Kind, g.Key.Status, Count = g.Count() })
                .ToDictionary(g => (g.Kind, g.Status), g => g.Count);
        }

        // Hạn chỉ tính một lần từ lần gửi đầu nên so với lần trả lời đầu tiên; ReviewedDate bị ghi đè khi xét lại nên lấy từ lịch sử
        private DashboardOnTimeDto FindRegistrationOnTime(DateTime start, DateTime end)
        {
            var registrations = _khoDbContext.SubmissionRegistrations
                .Where(r => r.FirstSubmittedDate >= start && r.FirstSubmittedDate < end && r.ResponseDeadline != null)
                .Select(r => new DashboardDeadlineRowDto { Id = r.Id, Deadline = r.ResponseDeadline!.Value });
            var responses = _khoDbContext.SubmissionStatusHistories
                .Where(h => h.RefType == SubmissionConst.REF_TYPE_REGISTRATION && h.FromStatus == SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM)
                .GroupBy(h => h.RefId).Select(g => new DashboardResponseRowDto { RefId = g.Key, ResponseDate = g.Min(h => h.CreatedDate) });
            return CountOnTime(registrations, responses);
        }

        private DashboardOnTimeDto FindRequestOnTime(DateTime start, DateTime end)
        {
            var requests = _khoDbContext.UsageRequests
                .Where(r => r.ReceivedDate >= start && r.ReceivedDate < end && r.Status != UsageRequestConst.STATUS_CANCELLED)
                .Select(r => new DashboardDeadlineRowDto { Id = r.Id, Deadline = r.Deadline });
            var responses = _khoDbContext.SubmissionStatusHistories
                .Where(h => h.RefType == UsageRequestConst.REF_TYPE_USAGE_REQUEST
                    && (h.ToStatus == UsageRequestConst.STATUS_DONE || h.ToStatus == UsageRequestConst.STATUS_REJECTED) && h.FromStatus != h.ToStatus)
                .GroupBy(h => h.RefId).Select(g => new DashboardResponseRowDto { RefId = g.Key, ResponseDate = g.Min(h => h.CreatedDate) });
            return CountOnTime(requests, responses);
        }

        // Đã trả lời: đúng hạn khi trong ngày hạn; chưa trả lời: quá hạn thì tính trễ, còn hạn thì chưa tính
        private DashboardOnTimeDto CountOnTime(IQueryable<DashboardDeadlineRowDto> items, IQueryable<DashboardResponseRowDto> responses)
        {
            var today = GetVietnamTime().Date;
            var result = (from i in items
                          join p in responses on i.Id equals p.RefId into matched
                          from p in matched.DefaultIfEmpty()
                          select new { i.Deadline, ResponseDate = (DateTime?)p.ResponseDate })
                         .GroupBy(x => 1)
                         .Select(g => new DashboardOnTimeDto
                         {
                             OnTimeCount = g.Count(x => x.ResponseDate < x.Deadline.Date.AddDays(1)),
                             Total = g.Count(x => x.ResponseDate != null || x.Deadline < today),
                         })
                         .FirstOrDefault() ?? new DashboardOnTimeDto();
            result.Percent = result.Total == 0 ? null : Math.Round(result.OnTimeCount * 100d / result.Total, 1);
            return result;
        }

        // Lỗi toàn vẹn chưa khắc phục; hồ sơ / tài liệu đã huỷ thì không còn gì để khắc phục
        private IQueryable<DashboardPendingIntegrityErrorDto> QueryPendingIntegrityErrors()
        {
            return from e in _khoDbContext.IntegrityCheckErrors
                   join r in _khoDbContext.IntegrityCheckRuns on e.RunId equals r.Id
                   join d in _khoDbContext.ArchiveDossiers on e.DossierId equals d.Id
                   where e.FixStatus == IntegrityCheckConst.FIX_PENDING && d.Status != ArchiveConst.STATUS_DESTROYED
                       && (e.DocumentId == null || _khoDbContext.ArchiveDocuments.Any(x => x.Id == e.DocumentId))
                   select new DashboardPendingIntegrityErrorDto { Id = e.Id, RunId = e.RunId };
        }

        // Lượt kiểm chữ ký hoàn thành gần nhất (trong khoảng nếu có)
        private int? FindLastSignatureTaskId(DateTime? start, DateTime? end)
        {
            return _khoDbContext.BackgroundTasks
                .Where(t => t.Kind == BackgroundTaskConst.KIND_SIGNATURE_CHECK && t.Status == BackgroundTaskConst.STATUS_SUCCEEDED
                    && (start == null || t.FinishedDate >= start) && (end == null || t.FinishedDate < end))
                .OrderByDescending(t => t.Id).Select(t => (int?)t.Id).FirstOrDefault();
        }

        private static ExcelSectionDto BuildNameCountSection(string title, IEnumerable<KeyValuePair<int, string>> names, Dictionary<int, int> counts)
        {
            var rows = names.Select(n => (IReadOnlyList<object>)[n.Value, counts.GetValueOrDefault(n.Key)]).ToList();
            rows.Add([DashboardConst.TOTAL_NAME, counts.Values.Sum()]);
            return new ExcelSectionDto { Title = title, Headers = [DashboardConst.COLUMN_STATUS, DashboardConst.COLUMN_COUNT], Rows = rows };
        }

        // Bảng hai chiều: dòng theo loại, cột theo trạng thái, có cột và dòng tổng
        private static ExcelSectionDto BuildCrossSection(string title, string rowHeader, IReadOnlyDictionary<int, string> rowNames,
            IReadOnlyDictionary<int, string> columnNames, Dictionary<(int Row, int Column), int> counts)
        {
            var rows = rowNames.Select(r => (IReadOnlyList<object>)[r.Value,
                .. columnNames.Keys.Select(c => (object)counts.GetValueOrDefault((r.Key, c))),
                counts.Where(x => x.Key.Row == r.Key).Sum(x => x.Value)]).ToList();
            rows.Add([DashboardConst.TOTAL_NAME, .. columnNames.Keys.Select(c => (object)counts.Where(x => x.Key.Column == c).Sum(x => x.Value)), counts.Values.Sum()]);
            return new ExcelSectionDto { Title = title, Headers = [rowHeader, .. columnNames.Values, DashboardConst.COLUMN_TOTAL], Rows = rows };
        }

        private static ExcelSectionDto BuildOnTimeSection(string title, DashboardOnTimeDto onTime)
        {
            var percent = onTime.Percent == null ? DashboardConst.EMPTY_TEXT
                : String.Format(CultureInfo.InvariantCulture, DashboardConst.PERCENT_FORMAT, onTime.Percent);
            return new ExcelSectionDto { Title = title, Headers = DashboardConst.ON_TIME_HEADERS, Rows = [[onTime.OnTimeCount, onTime.Total, percent]] };
        }

        // Khoảng [từ ngày, hết ngày đến); thiếu đầu nào thì lấy theo kỳ mặc định
        private (DateTime Start, DateTime End) ToPeriod(DashboardPeriodDto dto)
        {
            var toDate = (dto.ToDate ?? GetVietnamTime()).Date;
            // Chặn hai đầu của kiểu ngày để phép cộng / trừ ngày không tràn
            if (toDate == DateTime.MaxValue.Date || toDate.Year <= DashboardConst.EXPORT_MAX_YEARS)
            {
                throw new UserFriendlyException(ErrorCodes.DashboardErrorPeriodInvalid);
            }
            var fromDate = (dto.FromDate ?? toDate.AddDays(1 - DashboardConst.DEFAULT_PERIOD_DAYS)).Date;
            if (fromDate > toDate)
            {
                throw new UserFriendlyException(ErrorCodes.DashboardErrorPeriodInvalid);
            }
            return (fromDate, toDate.AddDays(1));
        }

        private static double ToMegabytes(long bytes) => Math.Round(bytes / DashboardConst.BYTES_PER_MB, 2);

        private static string FormatDate(DateTime date) => date.ToString(DashboardConst.DATE_FORMAT, CultureInfo.InvariantCulture);

        private static string FormatDateTime(DateTime date) => date.ToString(DashboardConst.DATE_TIME_FORMAT, CultureInfo.InvariantCulture);

        private static string FormatPeriod(DateTime start, DateTime end) =>
            String.Format(DashboardConst.PERIOD_FORMAT, FormatDate(start), FormatDate(end.AddDays(-1)));
    }
}
