using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.FormTemplate;
using kho.be.applications.Module.Archive.Dtos.ArchiveEdit;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    // Xuất toàn bộ lịch sử một hồ sơ (NĐ 113 Đ21.1) ra một PDF: sự kiện bảo quản (PREMIS), lịch sử sửa đặc tả, nhật ký truy cập, cũ → mới
    public class ArchiveHistoryExportService : BaseService, IArchiveHistoryExportService
    {
        private readonly IPermissionService _permissionService;
        private readonly IFormTemplatePdfExternal _formTemplatePdfExternal;

        public ArchiveHistoryExportService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveHistoryExportService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, IPermissionService permissionService, IFormTemplatePdfExternal formTemplatePdfExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _formTemplatePdfExternal = formTemplatePdfExternal;
        }

        // PDF lịch sử hồ sơ; nhật ký truy cập chỉ in các lượt gần nhất (ghi rõ trên đầu trang khi bị cắt)
        public ExportFileDto Export(int dossierId)
        {
            _logger.LogInformation($"{nameof(Export)} dossierId={dossierId}");
            ArchiveQueryHelper.EnsureDossierVisible(_khoDbContext, _permissionService, getCurrentUserId(), dossierId);
            var dossier = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => new { d.FileCode, d.Title }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            var docIds = _khoDbContext.ArchiveDocuments.Where(d => d.DossierId == dossierId).Select(d => new { d.Id, d.DocId }).ToDictionary(d => d.Id, d => d.DocId);

            var events = _khoDbContext.PreservationEvents.Where(e => e.DossierId == dossierId)
                .Select(e => new { e.EventDate, e.EventType, e.Detail, e.Outcome, e.AgentUserId }).ToList();
            var edits = _khoDbContext.ArchiveEditLogs.Where(l => l.DossierId == dossierId)
                .Select(l => new { l.CreatedDate, l.Kind, l.TargetType, l.TargetId, l.ChangesJson, l.Reason, l.CreatedBy }).ToList();
            var accessQuery = _khoDbContext.AccessLogs.Where(a => a.DossierId == dossierId);
            var accessTotal = accessQuery.Count();
            var accesses = accessQuery.OrderByDescending(a => a.CreatedDate).ThenByDescending(a => a.Id).Take(BackupConst.HISTORY_ACCESS_LIMIT)
                .Select(a => new { a.CreatedDate, a.Action, a.DocumentId, a.DocId, a.UserId, a.UserName }).ToList();

            var names = BackupFormat.UserNames(_khoDbContext, events.Select(e => e.AgentUserId).Concat(edits.Select(e => e.CreatedBy)));
            var entries = new List<(DateTime Date, string Kind, string Content, string User)>();
            foreach (var e in events)
            {
                var label = PreservationEventConst.TYPE_LABELS.GetValueOrDefault(e.EventType, e.EventType);
                var outcome = e.Outcome == PreservationEventConst.OUTCOME_FAILURE ? BackupConst.HISTORY_OUTCOME_FAILURE : String.Empty;
                var content = String.IsNullOrWhiteSpace(e.Detail)
                    ? String.Format(BackupConst.HISTORY_EVENT_NO_DETAIL_FORMAT, label, outcome)
                    : String.Format(BackupConst.HISTORY_EVENT_FORMAT, label, e.Detail, outcome);
                entries.Add((e.EventDate, BackupConst.HISTORY_KIND_EVENT, content, e.AgentUserId == null ? String.Empty : BackupFormat.NameOf(names, e.AgentUserId)));
            }
            foreach (var e in edits)
            {
                var changes = JsonSerializer.Deserialize<List<ArchiveEditChangeDto>>(e.ChangesJson) ?? [];
                var target = e.TargetType == ArchiveEditLogConst.TARGET_DOCUMENT
                    ? String.Format(BackupConst.HISTORY_TARGET_DOCUMENT_FORMAT, docIds.GetValueOrDefault(e.TargetId, e.TargetId.ToString(CultureInfo.InvariantCulture)))
                    : BackupConst.HISTORY_TARGET_DOSSIER;
                var changeText = String.Join(ArchiveEditLogConst.ERROR_SEPARATOR,
                    changes.Select(c => String.Format(BackupConst.HISTORY_CHANGE_FORMAT, c.Label, c.OldText ?? c.OldValue ?? BackupConst.EMPTY_TEXT, c.NewText ?? c.NewValue ?? BackupConst.EMPTY_TEXT)));
                var reason = String.IsNullOrWhiteSpace(e.Reason) ? String.Empty : String.Format(BackupConst.HISTORY_REASON_FORMAT, e.Reason);
                entries.Add((e.CreatedDate ?? DateTime.MinValue, BackupConst.HISTORY_KIND_EDIT,
                    String.Format(BackupConst.HISTORY_EDIT_FORMAT, BackupConst.HISTORY_EDIT_KIND_NAMES.GetValueOrDefault(e.Kind, String.Empty), target, changeText, reason),
                    BackupFormat.NameOf(names, e.CreatedBy)));
            }
            foreach (var a in accesses)
            {
                var document = a.DocumentId != null ? String.Format(BackupConst.HISTORY_ACCESS_DOCUMENT_FORMAT, a.DocId) : String.Empty;
                entries.Add((a.CreatedDate, BackupConst.HISTORY_KIND_ACCESS,
                    String.Format(BackupConst.HISTORY_ACCESS_FORMAT, AccessLogConst.ACTION_NAMES.GetValueOrDefault(a.Action, String.Empty), document),
                    a.UserName ?? String.Empty));
            }

            var rows = entries.OrderBy(e => e.Date).Select((e, i) => new[]
            {
                (i + 1).ToString(CultureInfo.InvariantCulture), BackupFormat.DateTime(e.Date), e.Kind, e.Content, e.User,
            }).ToList();
            var subtitle = String.Format(BackupConst.HISTORY_SUBTITLE_FORMAT, dossier.FileCode, dossier.Title);
            if (accessTotal > accesses.Count)
            {
                subtitle = String.Format(BackupConst.HISTORY_SUBTITLE_NOTE_FORMAT, subtitle,
                    String.Format(BackupConst.HISTORY_ACCESS_TRUNCATED_FORMAT, accesses.Count, accessTotal));
            }
            return new ExportFileDto
            {
                FileName = String.Format(BackupConst.HISTORY_FILE_NAME_FORMAT, dossier.FileCode),
                ContentType = ArchiveConst.PDF_MIME_TYPE,
                Content = _formTemplatePdfExternal.RenderList(BackupConst.HISTORY_TITLE, subtitle, BackupConst.HISTORY_COLUMNS, BackupConst.HISTORY_WEIGHTS, rows),
            };
        }
    }
}
