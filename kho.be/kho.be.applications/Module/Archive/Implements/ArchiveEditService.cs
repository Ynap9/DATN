using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveEdit;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Packaging.Implements;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    // Sửa đặc tả hồ sơ / văn bản trong DB (không sửa tệp gốc), lịch sử sửa cũ → mới, khôi phục, cập nhật AIP
    public class ArchiveEditService : BaseService, IArchiveEditService
    {
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly IArchiveAipService _archiveAipService;
        private readonly IPermissionService _permissionService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IFondsService _fondsService;
        private readonly IAccessLogService _accessLogService;
        private readonly ISearchIndexService _searchIndexService;

        public ArchiveEditService(KhoDbContext khoDbContext, IMapper mapper, ILogger<ArchiveEditService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPackageConfigService packageConfigService, IPreservationEventService preservationEventService, IArchiveAipService archiveAipService,
            IFileStorageExternal fileStorageExternal, IFondsService fondsService, IPermissionService permissionService, IAccessLogService accessLogService,
            ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _packageConfigService = packageConfigService;
            _preservationEventService = preservationEventService;
            _archiveAipService = archiveAipService;
            _fileStorageExternal = fileStorageExternal;
            _fondsService = fondsService;
            _accessLogService = accessLogService;
            _searchIndexService = searchIndexService;
        }

        // Sửa các trường hồ sơ viên chức được sửa; lý do bắt buộc
        public void UpdateDossier(UpdateArchiveDossierDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(UpdateDossier)} dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorEditReasonRequired);
            }
            var dossier = _khoDbContext.ArchiveDossiers.FirstOrDefault(d => d.Id == dto.Id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            var newValues = _packageConfigService.BuildDossierElementValues(dossier);
            var input = new Dictionary<string, string?>
            {
                [ArchiveConst.ELEMENT_TITLE] = dto.Title,
                [ArchiveConst.ELEMENT_SOURCE] = dto.Source,
                [ArchiveConst.ELEMENT_START_DATE] = dto.StartDate,
                [ArchiveConst.ELEMENT_END_DATE] = dto.EndDate,
                [ArchiveConst.ELEMENT_LANGUAGE] = dto.Language,
                [ArchiveConst.ELEMENT_KEYWORD] = dto.Keyword,
                [ArchiveConst.ELEMENT_NUMBER_OF_PAPER] = dto.NumberOfPaper,
                [ArchiveConst.ELEMENT_MAINTENANCE] = dto.Maintenance,
                [ArchiveConst.ELEMENT_MODE] = dto.Mode,
                [ArchiveConst.ELEMENT_FORMAT] = dto.Format,
                [ArchiveConst.ELEMENT_INFOR_SIGN] = dto.InforSign,
                [ArchiveConst.ELEMENT_CONFIDENCE_LEVEL] = dto.ConfidenceLevel,
                [ArchiveConst.ELEMENT_PAPER_FILE_CODE] = dto.PaperFileCode,
                [ArchiveConst.ELEMENT_DESCRIPTION] = dto.Description,
            };
            foreach (var (element, value) in input)
            {
                newValues[element] = (value ?? String.Empty).Trim();
            }
            SaveDossier(dossier, newValues, reason, ArchiveEditLogConst.KIND_EDIT, null, currentUserId);
        }

        // Sửa giá trị các trường "Cho sửa" của văn bản; lý do không bắt buộc
        public void UpdateDocument(UpdateArchiveDocumentDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(UpdateDocument)} dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var document = _khoDbContext.ArchiveDocuments.FirstOrDefault(d => d.Id == dto.Id)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            var requested = dto.Values.ToDictionary(v => v.Key, v => (v.Value ?? String.Empty).Trim());
            SaveDocument(document, requested, (dto.Reason ?? String.Empty).Trim(), ArchiveEditLogConst.KIND_EDIT, null, currentUserId);
        }

        // Lịch sử sửa của hồ sơ, mới → cũ, cuối là dòng Giá trị ban đầu
        public List<ViewArchiveEditLogDto> FindDossierEditLogs(int dossierId)
        {
            _logger.LogInformation($"{nameof(FindDossierEditLogs)} dossierId={dossierId}");
            _permissionService.EnsureDossierVisible(getCurrentUserId(), dossierId);
            var createdDate = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => new { d.CreatedDate }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            return BuildEditLogs(ArchiveEditLogConst.TARGET_DOSSIER, dossierId, createdDate.CreatedDate);
        }

        // Lịch sử sửa của văn bản, mới → cũ, cuối là dòng Giá trị ban đầu
        public List<ViewArchiveEditLogDto> FindDocumentEditLogs(int documentId)
        {
            _logger.LogInformation($"{nameof(FindDocumentEditLogs)} documentId={documentId}");
            _permissionService.EnsureDocumentVisible(getCurrentUserId(), documentId);
            var createdDate = _khoDbContext.ArchiveDocuments.Where(d => d.Id == documentId).Select(d => new { d.CreatedDate }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            return BuildEditLogs(ArchiveEditLogConst.TARGET_DOCUMENT, documentId, createdDate.CreatedDate);
        }

        // Hộp xác nhận khôi phục: mỗi trường của lần sửa, giá trị hiện tại và giá trị sau khôi phục (giá trị cũ của lần sửa đó)
        public List<ArchiveRestorePreviewItemDto> PreviewRestore(int logId)
        {
            _logger.LogInformation($"{nameof(PreviewRestore)} logId={logId}");
            var log = _khoDbContext.ArchiveEditLogs.FirstOrDefault(l => l.Id == logId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorEditLogNotFound);
            _permissionService.EnsureDossierVisible(getCurrentUserId(), log.DossierId);
            if (ArchiveEditLogConst.NON_EDIT_KINDS.Contains(log.Kind))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorEditLogNotRestorable);
            }
            var changes = JsonSerializer.Deserialize<List<ArchiveEditChangeDto>>(log.ChangesJson) ?? [];
            var kind = _khoDbContext.ArchiveDossiers.IgnoreQueryFilters().Where(d => d.Id == log.DossierId).Select(d => d.Kind).First();
            var sipPackageType = ArchiveConst.KIND_SIP_PACKAGE_TYPES[kind];
            Dictionary<string, string> currentValues;
            List<PackageSchemaField> schemaFields;
            if (log.TargetType == ArchiveEditLogConst.TARGET_DOSSIER)
            {
                var dossier = _khoDbContext.ArchiveDossiers.AsNoTracking().FirstOrDefault(d => d.Id == log.TargetId)
                    ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
                currentValues = _packageConfigService.BuildDossierElementValues(dossier);
                schemaFields = _packageConfigService.GetVerifyConfig(sipPackageType, [PackageSchemaConst.METADATA_PACKAGE]).Schemas.First().Fields;
            }
            else
            {
                currentValues = (from v in _khoDbContext.ArchiveDocumentDatas
                                 join f in _khoDbContext.DocumentFields on v.FieldId equals f.Id
                                 where v.DocumentId == log.TargetId
                                 select new { f.Code, v.Value })
                                .AsEnumerable()
                                .GroupBy(v => v.Code)
                                .ToDictionary(g => g.Key, g => g.First().Value);
                schemaFields = _packageConfigService.GetVerifyConfig(sipPackageType, [PackageSchemaConst.METADATA_TEXT]).Schemas.First().Fields;
            }
            var fieldsByElement = schemaFields.GroupBy(f => f.ElementName).ToDictionary(g => g.Key, g => g.First());
            var codeNames = _packageConfigService.FindCodeNames(schemaFields.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList());
            return changes.Select(c => new ArchiveRestorePreviewItemDto
            {
                Field = c.Field,
                Label = c.Label,
                Current = FormatText(currentValues.GetValueOrDefault(c.Field), fieldsByElement.GetValueOrDefault(c.Field), codeNames),
                AfterRestore = c.OldText,
            }).ToList();
        }

        // Đặt các trường của một lần sửa về giá trị cũ của lần đó; ghi thành lần sửa mới, qua đủ kiểm như lần sửa thường
        public void Restore(int logId, RestoreArchiveEditLogDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Restore)} logId={logId}, dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorEditReasonRequired);
            }
            var log = _khoDbContext.ArchiveEditLogs.AsNoTracking().FirstOrDefault(l => l.Id == logId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorEditLogNotFound);
            if (ArchiveEditLogConst.NON_EDIT_KINDS.Contains(log.Kind))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorEditLogNotRestorable);
            }
            var changes = JsonSerializer.Deserialize<List<ArchiveEditChangeDto>>(log.ChangesJson) ?? [];
            if (log.TargetType == ArchiveEditLogConst.TARGET_DOSSIER)
            {
                var dossier = _khoDbContext.ArchiveDossiers.FirstOrDefault(d => d.Id == log.TargetId)
                    ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
                var newValues = _packageConfigService.BuildDossierElementValues(dossier);
                foreach (var change in changes)
                {
                    newValues[change.Field] = change.OldValue ?? String.Empty;
                }
                SaveDossier(dossier, newValues, reason, ArchiveEditLogConst.KIND_RESTORE, log.Id, currentUserId);
            }
            else
            {
                var document = _khoDbContext.ArchiveDocuments.FirstOrDefault(d => d.Id == log.TargetId)
                    ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
                var requested = changes.GroupBy(c => c.Field).ToDictionary(g => g.Key, g => g.First().OldValue ?? String.Empty);
                SaveDocument(document, requested, reason, ArchiveEditLogConst.KIND_RESTORE, log.Id, currentUserId);
            }
        }

        // Đưa việc dựng lại AIP từ đặc tả hiện hành vào tác vụ nền
        public ViewArchiveRebuildAipDto RebuildAip(int dossierId)
        {
            _logger.LogInformation($"{nameof(RebuildAip)} dossierId={dossierId}");
            var dossier = _khoDbContext.ArchiveDossiers.Where(d => d.Id == dossierId).Select(d => new { d.Status, d.AipOutdated, d.AipSealedDate }).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            if (dossier.Status != ArchiveConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotActive);
            }
            // Gói còn đúng đặc tả nhưng chưa niêm phong được thì vẫn cho dựng lại để niêm phong
            if (!dossier.AipOutdated && dossier.AipSealedDate != null)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorAipUpToDate);
            }
            return new ViewArchiveRebuildAipDto { BackgroundTaskId = _archiveAipService.EnqueueBuild(dossierId, Guid.NewGuid()) };
        }

        // Khung màn sửa văn bản: đường dẫn, loại, vị trí trong hồ sơ, văn bản trước / sau, URL tạm PDF, các trường theo thứ tự của loại
        public FindArchiveDocumentForEditDto FindDocumentForEdit(int documentId)
        {
            _logger.LogInformation($"{nameof(FindDocumentForEdit)} documentId={documentId}");
            _permissionService.EnsureDocumentVisible(getCurrentUserId(), documentId);
            var item = (from x in _khoDbContext.ArchiveDocuments
                        join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                        join f in _khoDbContext.Fonds.IgnoreQueryFilters() on d.FondsId equals f.Id
                        join t in _khoDbContext.DocumentTypes.IgnoreQueryFilters() on x.DocumentTypeId equals t.Id
                        where x.Id == documentId && !x.Deleted && d.Status != ArchiveConst.STATUS_REJECTED
                        select new
                        {
                            Document = x,
                            d.FileCode,
                            d.Kind,
                            d.Status,
                            d.FondsId,
                            d.GroupId,
                            FondsCode = f.Code,
                            FondsName = f.Name,
                            TypeCode = t.Code,
                            TypeName = t.Name,
                        })
                       .FirstOrDefault()
                       ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentNotFound);
            var document = item.Document;
            _permissionService.EnsureDossierNotDestroyed(document.DossierId);
            var siblingIds = _khoDbContext.ArchiveDocuments.Where(x => x.DossierId == document.DossierId)
                .OrderBy(x => x.OrderNo).ThenBy(x => x.Id).Select(x => x.Id).ToList();
            var index = siblingIds.IndexOf(document.Id);

            var fields = _khoDbContext.DocumentFields.Where(f => f.DocumentTypeId == document.DocumentTypeId).OrderBy(f => f.SortOrder).ThenBy(f => f.Id).ToList();
            var values = _khoDbContext.ArchiveDocumentDatas.Where(v => v.DocumentId == document.Id)
                .Select(v => new { v.FieldId, v.Value }).AsEnumerable()
                .GroupBy(v => v.FieldId).ToDictionary(g => g.Key, g => g.First().Value);
            var schemaFields = _packageConfigService.GetVerifyConfig(ArchiveConst.KIND_SIP_PACKAGE_TYPES[item.Kind], [PackageSchemaConst.METADATA_TEXT]).Schemas.First().Fields
                .GroupBy(f => f.ElementName).ToDictionary(g => g.Key, g => g.First());
            var codeGroups = fields.Where(f => f.Source == DocumentTypeConst.SOURCE_TT05)
                .Select(f => schemaFields.GetValueOrDefault(f.Code)?.CodeGroup).OfType<string>().Distinct().ToList();
            var codesByGroup = _packageConfigService.FindCodeNames(codeGroups).GroupBy(c => c.Key.Group)
                .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Key.Code).Select(c => new ArchiveFilterCodeDto { Code = c.Key.Code, Name = c.Value }).ToList());
            var editFields = fields.Select(f =>
            {
                var schemaField = f.Source == DocumentTypeConst.SOURCE_TT05 ? schemaFields.GetValueOrDefault(f.Code) : null;
                return new ArchiveDocumentEditFieldDto
                {
                    Code = f.Code,
                    Label = f.Label,
                    DataType = schemaField?.DataType ?? f.DataType ?? PackageSchemaFieldConst.DATA_TYPE_TEXT,
                    CodeGroup = schemaField?.CodeGroup,
                    AllowMultipleValues = schemaField?.AllowMultipleValues ?? false,
                    MaxLength = schemaField != null ? schemaField.MaxLength : f.MaxLength,
                    AllowEdit = f.AllowEdit && !DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS.Contains(f.Code),
                    IsRequired = schemaField?.Requirement == PackageSchemaFieldConst.REQUIRED,
                    Source = f.Source,
                    Value = values.GetValueOrDefault(f.Id),
                    Codes = schemaField?.CodeGroup != null ? codesByGroup.GetValueOrDefault(schemaField.CodeGroup) ?? [] : [],
                };
            }).ToList();

            // Màn sửa hiện PDF ngay khi mở nên tính là một lần xem văn bản
            _accessLogService.Add(AccessLogConst.ACTION_VIEW_DOCUMENT, document.DossierId, document.Id);
            return new FindArchiveDocumentForEditDto
            {
                Id = document.Id,
                DocId = document.DocId,
                OrderNo = document.OrderNo,
                Subject = editFields.FirstOrDefault(f => f.Code == ArchiveConst.ELEMENT_SUBJECT)?.Value,
                DossierId = document.DossierId,
                DossierFileCode = item.FileCode,
                DossierStatus = item.Status,
                FondsId = item.FondsId,
                FondsCode = item.FondsCode,
                FondsName = item.FondsName,
                GroupPath = _fondsService.FindGroupPath(item.FondsId, item.GroupId),
                DocumentTypeId = document.DocumentTypeId,
                DocumentTypeCode = item.TypeCode,
                DocumentTypeName = item.TypeName,
                Position = index + 1,
                Total = siblingIds.Count,
                PreviousId = index > 0 ? siblingIds[index - 1] : null,
                NextId = index >= 0 && index < siblingIds.Count - 1 ? siblingIds[index + 1] : null,
                FileUrl = _fileStorageExternal.GetTemporaryUrl(document.ObjectKey, document.FileName,
                    TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true),
                FileName = document.FileName,
                Warning = document.Warning,
                EditableCount = editFields.Count(f => f.AllowEdit),
                LockedCount = editFields.Count(f => !f.AllowEdit),
                Fields = editFields,
            };
        }

        // Một lần lưu hồ sơ (sửa hoặc khôi phục): kiểm trạng thái, giá trị, ngày, thời hạn so với văn bản; ghi giá trị, năm hết hạn,
        // dòng lịch sử, sự kiện PREMIS, nhật ký và bật AipOutdated trong một SaveChanges
        private void SaveDossier(ArchiveDossier dossier, Dictionary<string, string> newValues, string reason, int kind, int? restoreOfId, string? userId)
        {
            if (dossier.Status != ArchiveConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotActive);
            }
            if (reason.Length > ArchiveConst.DECISION_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, ArchiveConst.DECISION_NOTE_MAX_LENGTH));
            }
            var sipPackageType = ArchiveConst.KIND_SIP_PACKAGE_TYPES[dossier.Kind];
            var config = _packageConfigService.GetVerifyConfig(sipPackageType, [PackageSchemaConst.METADATA_PACKAGE]);
            var schemaFields = config.Schemas.First().Fields;
            var oldValues = _packageConfigService.BuildDossierElementValues(dossier);
            // Trường không thuộc bộ trường của loại hồ sơ này thì giữ nguyên, không xoá theo ô trống gửi lên
            foreach (var element in ArchiveEditLogConst.DOSSIER_EDITABLE_ELEMENTS.Where(e => schemaFields.All(f => f.ElementName != e)))
            {
                newValues[element] = oldValues.GetValueOrDefault(element, String.Empty);
            }
            var changed = ArchiveEditLogConst.DOSSIER_EDITABLE_ELEMENTS
                .Where(e => oldValues.GetValueOrDefault(e, String.Empty) != newValues.GetValueOrDefault(e, String.Empty))
                .ToList();
            if (changed.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorNoChange);
            }

            // Chỉ kiểm trường đổi, trường bắt buộc và trường bắt buộc theo điều kiện mà ô điều kiện vừa đổi
            var checkFields = schemaFields
                .Where(f => ArchiveEditLogConst.DOSSIER_EDITABLE_ELEMENTS.Contains(f.ElementName)
                    && (changed.Contains(f.ElementName)
                        || ArchiveEditLogConst.DOSSIER_REQUIRED_ELEMENTS.Contains(f.ElementName)
                        || (f.Requirement == PackageSchemaFieldConst.CONDITIONAL && f.ConditionElement != null && changed.Contains(f.ConditionElement))))
                .ToList();
            var validation = _packageConfigService.ValidateFields(sipPackageType, checkFields, e => newValues.GetValueOrDefault(e, String.Empty),
                config.CodesByGroup, dossier.FileCode);
            // Các trường (*) có trong bộ trường của loại hồ sơ luôn bắt buộc khi sửa, kể cả khi cấu hình gói để tùy chọn
            var requiredErrors = schemaFields
                .Where(f => ArchiveEditLogConst.DOSSIER_REQUIRED_ELEMENTS.Contains(f.ElementName) && f.Requirement != PackageSchemaFieldConst.REQUIRED
                    && newValues.GetValueOrDefault(f.ElementName, String.Empty).Length == 0)
                .Select(f => String.Format(PackageSessionConst.FIELD_REQUIRED_FORMAT, String.Format(PackageSessionConst.FIELD_LABEL_FORMAT, f.DisplayName, f.ElementName)))
                .ToList();
            var errors = validation.Errors.Concat(requiredErrors).ToList();
            if (errors.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFieldValueInvalid, String.Join(ArchiveEditLogConst.ERROR_SEPARATOR, errors));
            }
            DateTime? ParseDate(string element) => DateTime.TryParseExact(newValues.GetValueOrDefault(element), ArchiveConst.DATE_VALUE_FORMAT,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
            var startDate = ParseDate(ArchiveConst.ELEMENT_START_DATE);
            var endDate = ParseDate(ArchiveConst.ELEMENT_END_DATE);
            if (startDate != null && endDate != null && startDate > endDate)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorStartAfterEnd);
            }

            var codeNames = _packageConfigService.FindCodeNames(schemaFields.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList());
            var fieldsByElement = schemaFields.GroupBy(f => f.ElementName).ToDictionary(g => g.Key, g => g.First());
            var maintenance = newValues.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE, String.Empty);
            // Chỉ khi đổi thời hạn: hồ sơ không được ngắn hơn văn bản dài nhất; dữ liệu cũ lệch mà không đổi thời hạn vẫn lưu được
            if (changed.Contains(ArchiveConst.ELEMENT_MAINTENANCE) && FindMaintenanceRank(maintenance) is var newRank && newRank >= 0)
            {
                var longest = (from v in _khoDbContext.ArchiveDocumentDatas
                               join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                               join x in _khoDbContext.ArchiveDocuments on v.DocumentId equals x.Id
                               where x.DossierId == dossier.Id && !x.Deleted && f.Code == ArchiveConst.ELEMENT_MAINTENANCE
                               group v by v.Value into g
                               select new { Value = g.Key, Count = g.Count() })
                              .AsEnumerable()
                              .Select(m => new { m.Value, m.Count, Rank = FindMaintenanceRank(m.Value) })
                              .Where(m => m.Rank >= 0)
                              .OrderBy(m => m.Rank)
                              .FirstOrDefault();
                if (longest != null && longest.Rank < newRank)
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierMaintenanceTooShort, String.Format(ArchiveEditLogConst.MAINTENANCE_TOO_SHORT_FORMAT,
                        longest.Count, FormatText(longest.Value, fieldsByElement.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE), codeNames)));
                }
            }

            string? Optional(string element) => newValues.GetValueOrDefault(element) is { Length: > 0 } value ? value : null;
            dossier.Title = newValues.GetValueOrDefault(ArchiveConst.ELEMENT_TITLE, String.Empty);
            dossier.Source = Optional(ArchiveConst.ELEMENT_SOURCE);
            dossier.StartDate = startDate;
            dossier.EndDate = endDate;
            dossier.Language = newValues.GetValueOrDefault(ArchiveConst.ELEMENT_LANGUAGE, String.Empty);
            dossier.Keyword = Optional(ArchiveConst.ELEMENT_KEYWORD);
            dossier.NumberOfPaper = int.TryParse(newValues.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAPER), NumberStyles.None, CultureInfo.InvariantCulture, out var paper)
                ? paper : null;
            dossier.Maintenance = maintenance;
            dossier.Mode = newValues.GetValueOrDefault(ArchiveConst.ELEMENT_MODE, String.Empty);
            dossier.Format = Optional(ArchiveConst.ELEMENT_FORMAT);
            dossier.InforSign = Optional(ArchiveConst.ELEMENT_INFOR_SIGN);
            dossier.ConfidenceLevel = Optional(ArchiveConst.ELEMENT_CONFIDENCE_LEVEL);
            dossier.PaperFileCode = Optional(ArchiveConst.ELEMENT_PAPER_FILE_CODE);
            dossier.Description = Optional(ArchiveConst.ELEMENT_DESCRIPTION);
            // Năm hết hạn = năm kết thúc + số năm của thời hạn; Vĩnh viễn / Khác không có năm hết hạn
            if (changed.Contains(ArchiveConst.ELEMENT_END_DATE) || changed.Contains(ArchiveConst.ELEMENT_MAINTENANCE))
            {
                dossier.ExpiryYear = endDate != null && ArchiveConst.MAINTENANCE_YEARS.TryGetValue(maintenance, out var years) ? endDate.Value.Year + years : null;
            }
            // Chế độ sử dụng giới hạn mức công bố: Mật thì Ẩn, Có điều kiện thì cao nhất là mục lục. Đổi về Công khai không tự nâng lại
            var maxPublishLevel = dossier.Mode == PublishConst.MODE_SECRET ? PublishConst.LEVEL_HIDDEN
                : dossier.Mode == PublishConst.MODE_CONDITIONAL ? PublishConst.LEVEL_CATALOG : PublishConst.LEVEL_FULL_TEXT;
            if (dossier.PublishLevel > maxPublishLevel)
            {
                var oldPublish = new { dossier.PublishLevel, dossier.PublishNationalityScope, dossier.PublishOrganizationScope };
                dossier.PublishLevel = maxPublishLevel;
                if (maxPublishLevel == PublishConst.LEVEL_HIDDEN)
                {
                    dossier.PublishNationalityScope = null;
                    dossier.PublishOrganizationScope = null;
                }
                AddAuditLog(AuditLogConstants.ACTION_PUBLISH_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(PublishConst.AUDIT_LOWER_BY_MODE_FORMAT, dossier.FileCode, PublishConst.LEVEL_NAMES.GetValueOrDefault(oldPublish.PublishLevel, String.Empty),
                        PublishConst.LEVEL_NAMES.GetValueOrDefault(maxPublishLevel, String.Empty)),
                    oldPublish, new { dossier.PublishLevel, dossier.PublishNationalityScope, dossier.PublishOrganizationScope });
            }
            var now = GetVietnamTime();
            dossier.AipOutdated = true;
            // Luôn gán ModifiedDate: tác vụ dựng AIP so mốc này để biết có lần sửa chen vào lúc đang dựng
            dossier.ModifiedBy = userId;
            dossier.ModifiedDate = now;

            var changes = changed.Select(e =>
            {
                var field = fieldsByElement.GetValueOrDefault(e);
                var oldValue = oldValues.GetValueOrDefault(e, String.Empty);
                var newValue = newValues.GetValueOrDefault(e, String.Empty);
                return new ArchiveEditChangeDto
                {
                    Field = e,
                    Label = field?.DisplayName ?? e,
                    OldValue = oldValue.Length > 0 ? oldValue : null,
                    NewValue = newValue.Length > 0 ? newValue : null,
                    OldText = FormatText(oldValue, field, codeNames),
                    NewText = FormatText(newValue, field, codeNames),
                };
            }).ToList();
            var labels = String.Join(ArchiveEditLogConst.FIELD_SEPARATOR, changes.Select(c => c.Label));
            _khoDbContext.ArchiveEditLogs.Add(new ArchiveEditLog
            {
                TargetType = ArchiveEditLogConst.TARGET_DOSSIER,
                TargetId = dossier.Id,
                DossierId = dossier.Id,
                Kind = kind,
                ChangesJson = JsonSerializer.Serialize(changes),
                Reason = reason,
                RestoreOfId = restoreOfId,
                CreatedBy = userId,
                CreatedDate = now,
            });
            var detail = String.Format(kind == ArchiveEditLogConst.KIND_RESTORE ? ArchiveEditLogConst.EVENT_RESTORE_DETAIL_FORMAT : ArchiveEditLogConst.EVENT_DETAIL_FORMAT, labels, reason);
            _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_METADATA_MODIFICATION,
                detail.Length > PreservationEventConst.DETAIL_MAX_LENGTH ? detail[..PreservationEventConst.DETAIL_MAX_LENGTH] : detail,
                PreservationEventConst.OUTCOME_SUCCESS, userId);
            AddAuditLog(kind == ArchiveEditLogConst.KIND_RESTORE ? AuditLogConstants.ACTION_ARCHIVE_EDIT_RESTORE : AuditLogConstants.ACTION_ARCHIVE_DOSSIER_EDIT,
                AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(ArchiveEditLogConst.AUDIT_EDIT_FORMAT, dossier.FileCode, labels),
                changes.ToDictionary(c => c.Field, c => c.OldValue), changes.ToDictionary(c => c.Field, c => c.NewValue));
            _searchIndexService.Enqueue(dossier.Id);
            _khoDbContext.SaveChanges();
        }

        // Một lần lưu văn bản (sửa hoặc khôi phục): chỉ trường "Cho sửa"; kiểm giá trị theo cấu hình gói (TT05) hoặc kiểu / độ dài
        // của trường nội bộ, thời hạn không dài hơn hồ sơ; ghi dòng giá trị, lịch sử, sự kiện, nhật ký, bật AipOutdated của hồ sơ
        private void SaveDocument(ArchiveDocument document, Dictionary<string, string> requested, string reason, int kind, int? restoreOfId, string? userId)
        {
            var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == document.DossierId);
            if (dossier.Status != ArchiveConst.STATUS_ACTIVE)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotActive);
            }
            if (reason.Length > ArchiveConst.DECISION_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, ArchiveConst.DECISION_NOTE_MAX_LENGTH));
            }
            var fields = _khoDbContext.DocumentFields.Where(f => f.DocumentTypeId == document.DocumentTypeId).ToList();
            var fieldsByCode = fields.ToDictionary(f => f.Code);
            var fieldIds = fields.Select(f => f.Id).ToList();
            var datas = _khoDbContext.ArchiveDocumentDatas.Where(v => v.DocumentId == document.Id && fieldIds.Contains(v.FieldId)).ToList();
            var oldValues = datas.GroupBy(v => v.FieldId).ToDictionary(g => fields.First(f => f.Id == g.Key).Code, g => g.First().Value);

            var changedFields = new List<DocumentField>();
            foreach (var (code, value) in requested)
            {
                if (!fieldsByCode.TryGetValue(code, out var field))
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorFieldNotEditable, String.Format(ArchiveEditLogConst.FIELD_NOT_EDITABLE_FORMAT, code));
                }
                if (oldValues.GetValueOrDefault(code, String.Empty) == value)
                {
                    continue;
                }
                if (!field.AllowEdit || DocumentTypeConst.LOCKED_ALLOW_EDIT_FIELDS.Contains(code))
                {
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorFieldNotEditable, String.Format(ArchiveEditLogConst.FIELD_NOT_EDITABLE_FORMAT, field.Label));
                }
                changedFields.Add(field);
            }
            if (changedFields.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorNoChange);
            }
            var newValues = new Dictionary<string, string>(oldValues);
            foreach (var field in changedFields)
            {
                newValues[field.Code] = requested[field.Code];
            }

            var sipPackageType = ArchiveConst.KIND_SIP_PACKAGE_TYPES[dossier.Kind];
            var config = _packageConfigService.GetVerifyConfig(sipPackageType, [PackageSchemaConst.METADATA_TEXT]);
            var textFields = config.Schemas.First().Fields.GroupBy(f => f.ElementName).ToDictionary(g => g.Key, g => g.First());
            // Trường TT05 kiểm theo cấu hình gói; trường nội bộ dựng lược đồ tạm từ kiểu / độ dài của trường
            var schemaByCode = fields.ToDictionary(f => f.Code, f => f.Source == DocumentTypeConst.SOURCE_TT05 && textFields.TryGetValue(f.Code, out var textField)
                ? textField
                : new PackageSchemaField
                {
                    ElementName = f.Code,
                    DisplayName = f.Label,
                    DataType = f.DataType ?? PackageSchemaFieldConst.DATA_TYPE_TEXT,
                    MaxLength = f.MaxLength,
                    Requirement = PackageSchemaFieldConst.OPTIONAL,
                });
            var changedCodes = changedFields.Select(f => f.Code).ToList();
            var checkFields = schemaByCode.Values
                .Where(f => changedCodes.Contains(f.ElementName)
                    || f.Requirement == PackageSchemaFieldConst.REQUIRED
                    || (f.Requirement == PackageSchemaFieldConst.CONDITIONAL && f.ConditionElement != null && changedCodes.Contains(f.ConditionElement)))
                .ToList();
            var validation = _packageConfigService.ValidateFields(sipPackageType, checkFields, c => newValues.GetValueOrDefault(c, String.Empty),
                config.CodesByGroup, dossier.FileCode);
            if (validation.Errors.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorFieldValueInvalid, String.Join(ArchiveEditLogConst.ERROR_SEPARATOR, validation.Errors));
            }

            var codeNames = _packageConfigService.FindCodeNames(schemaByCode.Values.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList());
            // Chỉ khi đổi thời hạn văn bản: không được dài hơn thời hạn hồ sơ (07 Khác không so)
            if (changedCodes.Contains(ArchiveConst.ELEMENT_MAINTENANCE))
            {
                var newMaintenance = newValues.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE, String.Empty);
                var newRank = FindMaintenanceRank(newMaintenance);
                var dossierRank = FindMaintenanceRank(dossier.Maintenance);
                if (newRank >= 0 && dossierRank >= 0 && newRank < dossierRank)
                {
                    var maintenanceField = schemaByCode.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE);
                    throw new UserFriendlyException(ErrorCodes.ArchiveErrorDocumentMaintenanceTooLong, String.Format(ArchiveEditLogConst.DOCUMENT_MAINTENANCE_TOO_LONG_FORMAT,
                        FormatText(newMaintenance, maintenanceField, codeNames), FormatText(dossier.Maintenance, maintenanceField, codeNames)));
                }
            }

            foreach (var field in changedFields)
            {
                var value = newValues[field.Code];
                var data = datas.FirstOrDefault(v => v.FieldId == field.Id);
                // Giá trị rỗng là xoá dòng (bảng không xoá mềm)
                if (value.Length == 0)
                {
                    if (data != null)
                    {
                        _khoDbContext.ArchiveDocumentDatas.Remove(data);
                    }
                    continue;
                }
                if (data == null)
                {
                    data = new ArchiveDocumentData { DocumentId = document.Id, FieldId = field.Id };
                    _khoDbContext.ArchiveDocumentDatas.Add(data);
                }
                var dataType = schemaByCode[field.Code].DataType;
                data.Value = value;
                data.ShortValue = value.Length > ArchiveConst.SHORT_VALUE_MAX_LENGTH ? value[..ArchiveConst.SHORT_VALUE_MAX_LENGTH] : value;
                data.DateValue = dataType == PackageSchemaFieldConst.DATA_TYPE_DATE
                    && DateTime.TryParseExact(value, ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
                data.NumberValue = dataType == PackageSchemaFieldConst.DATA_TYPE_NUMBER
                    && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : null;
            }
            // Dạng mã văn bản chỉ cảnh báo; sửa mã văn bản thì cảnh báo tính lại (đúng dạng thì xoá)
            if (changedCodes.Contains(PackageSessionConst.DOC_CODE))
            {
                var warning = validation.Warnings.Count > 0 ? String.Join(ArchiveEditLogConst.ERROR_SEPARATOR, validation.Warnings) : null;
                document.Warning = warning?.Length > ArchiveConst.WARNING_MAX_LENGTH ? warning[..ArchiveConst.WARNING_MAX_LENGTH] : warning;
            }
            var now = GetVietnamTime();
            document.ModifiedBy = userId;
            document.ModifiedDate = now;
            dossier.AipOutdated = true;
            dossier.ModifiedBy = userId;
            dossier.ModifiedDate = now;

            var changes = changedFields.Select(f =>
            {
                var schemaField = schemaByCode[f.Code];
                var oldValue = oldValues.GetValueOrDefault(f.Code, String.Empty);
                var newValue = newValues[f.Code];
                return new ArchiveEditChangeDto
                {
                    Field = f.Code,
                    Label = f.Label,
                    OldValue = oldValue.Length > 0 ? oldValue : null,
                    NewValue = newValue.Length > 0 ? newValue : null,
                    OldText = FormatText(oldValue, schemaField, codeNames),
                    NewText = FormatText(newValue, schemaField, codeNames),
                };
            }).ToList();
            var labels = String.Join(ArchiveEditLogConst.FIELD_SEPARATOR, changes.Select(c => c.Label));
            _khoDbContext.ArchiveEditLogs.Add(new ArchiveEditLog
            {
                TargetType = ArchiveEditLogConst.TARGET_DOCUMENT,
                TargetId = document.Id,
                DossierId = dossier.Id,
                Kind = kind,
                ChangesJson = JsonSerializer.Serialize(changes),
                Reason = reason.Length > 0 ? reason : null,
                RestoreOfId = restoreOfId,
                CreatedBy = userId,
                CreatedDate = now,
            });
            var detail = reason.Length > 0
                ? String.Format(kind == ArchiveEditLogConst.KIND_RESTORE ? ArchiveEditLogConst.EVENT_RESTORE_DETAIL_FORMAT : ArchiveEditLogConst.EVENT_DETAIL_FORMAT, labels, reason)
                : labels;
            _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOCUMENT, document.Id, PreservationEventConst.TYPE_METADATA_MODIFICATION,
                detail.Length > PreservationEventConst.DETAIL_MAX_LENGTH ? detail[..PreservationEventConst.DETAIL_MAX_LENGTH] : detail,
                PreservationEventConst.OUTCOME_SUCCESS, userId);
            AddAuditLog(kind == ArchiveEditLogConst.KIND_RESTORE ? AuditLogConstants.ACTION_ARCHIVE_EDIT_RESTORE : AuditLogConstants.ACTION_ARCHIVE_DOCUMENT_EDIT,
                AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(ArchiveEditLogConst.AUDIT_EDIT_FORMAT, document.DocId, labels),
                changes.ToDictionary(c => c.Field, c => c.OldValue), changes.ToDictionary(c => c.Field, c => c.NewValue));
            _searchIndexService.Enqueue(dossier.Id);
            _khoDbContext.SaveChanges();
        }

        // Dòng lịch sử của một đối tượng mới → cũ kèm tên người sửa, cuối là dòng Giá trị ban đầu dựng từ ngày tạo (không lưu)
        private List<ViewArchiveEditLogDto> BuildEditLogs(int targetType, int targetId, DateTime? createdDate)
        {
            var logs = (from l in _khoDbContext.ArchiveEditLogs
                        join u in _khoDbContext.Users on l.CreatedBy equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where l.TargetType == targetType && l.TargetId == targetId
                        orderby l.CreatedDate descending, l.Id descending
                        select new { Log = l, CreatedByName = u != null ? u.FullName : null })
                       .AsEnumerable()
                       .Select(x => new ViewArchiveEditLogDto
                       {
                           Id = x.Log.Id,
                           Kind = x.Log.Kind,
                           Changes = JsonSerializer.Deserialize<List<ArchiveEditChangeDto>>(x.Log.ChangesJson) ?? [],
                           Reason = x.Log.Reason,
                           CreatedDate = x.Log.CreatedDate,
                           CreatedByName = x.CreatedByName,
                           RestoreOfId = x.Log.RestoreOfId,
                           CanRestore = !ArchiveEditLogConst.NON_EDIT_KINDS.Contains(x.Log.Kind),
                       })
                       .ToList();
            logs.Add(new ViewArchiveEditLogDto
            {
                IsInitial = true,
                Note = ArchiveEditLogConst.INITIAL_NOTE,
                CreatedDate = createdDate,
            });
            return logs;
        }

        // Chuyển hồ sơ Đang lưu cùng phông sang nhóm nhỏ nhất của phông; hồ sơ đã ở nhóm đích bỏ qua. Mỗi hồ sơ một dòng lịch sử sửa,
        // không ghi sự kiện PREMIS, không bật AipOutdated vì nhóm không có trong AIP; phông đã đóng vẫn chuyển được. Trả số hồ sơ đã chuyển
        public int MoveGroup(MoveArchiveDossierGroupDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(MoveGroup)} dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorMoveReasonRequired);
            }
            if (reason.Length > ArchiveConst.DECISION_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, ArchiveConst.DECISION_NOTE_MAX_LENGTH));
            }
            var dossierIds = (dto.DossierIds ?? []).Distinct().ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id)).ToList();
            if (dossierIds.Count == 0 || dossiers.Count != dossierIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            }
            if (dossiers.Any(d => d.Status != ArchiveConst.STATUS_ACTIVE))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorMoveDossierNotActive);
            }
            var fondsId = dossiers[0].FondsId;
            if (dossiers.Any(d => d.FondsId != fondsId))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorMoveDossierFondsMismatch);
            }
            var target = _khoDbContext.FondsGroups.FirstOrDefault(g => g.Id == dto.TargetGroupId)
                ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorGroupNotFound);
            if (target.FondsId != fondsId)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorMoveGroupFondsMismatch);
            }
            if (_khoDbContext.FondsGroups.Any(g => g.ParentId == target.Id))
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorMoveGroupHasChildren);
            }
            var moving = dossiers.Where(d => d.GroupId != target.Id).OrderBy(d => d.FileCode).ToList();
            if (moving.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ArchiveErrorMoveDossierSameGroup);
            }
            var groupTexts = _fondsService.FindGroupTree(fondsId).ToDictionary(g => g.Id,
                g => g.Number != null ? String.Format(ArchiveEditLogConst.GROUP_TEXT_FORMAT, g.Number, g.Name) : g.Name);
            var targetText = groupTexts.GetValueOrDefault(target.Id, target.Name);
            var now = GetVietnamTime();
            foreach (var dossier in moving)
            {
                var change = new ArchiveEditChangeDto
                {
                    Field = ArchiveEditLogConst.MOVE_GROUP_FIELD,
                    Label = ArchiveEditLogConst.MOVE_GROUP_LABEL,
                    OldValue = dossier.GroupId.ToString(CultureInfo.InvariantCulture),
                    NewValue = target.Id.ToString(CultureInfo.InvariantCulture),
                    OldText = groupTexts.GetValueOrDefault(dossier.GroupId),
                    NewText = targetText,
                };
                _khoDbContext.ArchiveEditLogs.Add(new ArchiveEditLog
                {
                    TargetType = ArchiveEditLogConst.TARGET_DOSSIER,
                    TargetId = dossier.Id,
                    DossierId = dossier.Id,
                    Kind = ArchiveEditLogConst.KIND_MOVE_GROUP,
                    ChangesJson = JsonSerializer.Serialize(new List<ArchiveEditChangeDto> { change }),
                    Reason = reason,
                    CreatedBy = currentUserId,
                    CreatedDate = now,
                });
            }
            // Khoá theo Id hồ sơ: mã hồ sơ có thể trùng giữa các hồ sơ
            AddAuditLog(AuditLogConstants.ACTION_ARCHIVE_DOSSIER_MOVE_GROUP, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(ArchiveEditLogConst.AUDIT_MOVE_GROUP_FORMAT, moving.Count, targetText,
                    String.Join(ArchiveEditLogConst.FIELD_SEPARATOR, moving.Select(d => d.FileCode))),
                moving.ToDictionary(d => d.Id, d => d.GroupId), moving.ToDictionary(d => d.Id, _ => target.Id));
            foreach (var dossier in moving)
            {
                dossier.GroupId = target.Id;
                _searchIndexService.Enqueue(dossier.Id);
            }
            _khoDbContext.SaveChanges();
            return moving.Count;
        }

        // Thứ hạng thời hạn từ dài tới ngắn; mã ngoài bảng (07 Khác) là -1, không so
        private static int FindMaintenanceRank(string? code)
        {
            return code == null ? -1 : ArchiveEditLogConst.MAINTENANCE_ORDER.ToList().IndexOf(code);
        }

        // Chuỗi hiện của một giá trị thô: mã kèm tên "01 · Vĩnh viễn", 0-1 thành Có / Không, còn lại giữ nguyên; rỗng là null
        private string? FormatText(string? value, PackageSchemaField? field, Dictionary<(string Group, string Code), string> codeNames)
        {
            if (String.IsNullOrEmpty(value))
            {
                return null;
            }
            if (field?.CodeGroup != null)
            {
                var codes = field.AllowMultipleValues ? value.Split(',', StringSplitOptions.TrimEntries) : [value];
                return String.Join(ArchiveEditLogConst.FIELD_SEPARATOR, codes.Select(code =>
                    _packageConfigService.FindCodeName(codeNames, field.CodeGroup, code) is string name ? String.Format(ArchiveConst.CODE_NAME_FORMAT, code, name) : code));
            }
            if (field?.DataType == PackageSchemaFieldConst.DATA_TYPE_BOOLEAN)
            {
                return value == ArchiveConst.BOOLEAN_TRUE ? ArchiveEditLogConst.BOOLEAN_TRUE_TEXT : ArchiveEditLogConst.BOOLEAN_FALSE_TEXT;
            }
            return value;
        }
    }
}
