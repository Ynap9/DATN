using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Dtos.ArchiveEdit;
using kho.be.applications.Module.Archive.Implements;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Disposal.Dtos.DisposalList;
using kho.be.applications.Module.Disposal.Interfaces;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Disposal.Entities;
using kho.be.domain.Module.Packaging.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Disposal.Implements
{
    // Danh mục tài liệu lưu trữ số hết giá trị (TT05 Đ48): hồ sơ trùng lặp từ quyết trùng, hồ sơ / tài liệu hết hạn từ quét hằng năm;
    // chỉ dòng hết hạn được gia hạn (đánh giá lại) hoặc giữ lại; đề nghị huỷ và huỷ thật (TT05 Đ50) ở service đề nghị huỷ
    public class DisposalListService : BaseService, IDisposalListService
    {
        private readonly IArchiveEditService _archiveEditService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly INotificationService _notificationService;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IFormTemplateService _formTemplateService;
        private readonly IPermissionService _permissionService;
        private readonly ISearchIndexService _searchIndexService;

        public DisposalListService(KhoDbContext khoDbContext, IMapper mapper, ILogger<DisposalListService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IArchiveEditService archiveEditService, IPreservationEventService preservationEventService, INotificationService notificationService,
            IPackageConfigService packageConfigService, IFormTemplateService formTemplateService, IPermissionService permissionService,
            ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _archiveEditService = archiveEditService;
            _preservationEventService = preservationEventService;
            _notificationService = notificationService;
            _packageConfigService = packageConfigService;
            _formTemplateService = formTemplateService;
            _permissionService = permissionService;
            _searchIndexService = searchIndexService;
        }

        // Hồ sơ cũ vừa sang Xem xét hủy vì bị thay thế: thêm dòng Trùng lặp; không SaveChanges, lưu cùng lần quyết trùng
        public void AddForDuplicate(int oldDossierId, int newDossierId)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(AddForDuplicate)} oldDossierId={oldDossierId}, newDossierId={newDossierId}, userId={userId}");
            var oldDossier = _khoDbContext.ArchiveDossiers.Find(oldDossierId) ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            var newDossier = _khoDbContext.ArchiveDossiers.Find(newDossierId) ?? throw new UserFriendlyException(ErrorCodes.ArchiveErrorDossierNotFound);
            if (HasOpenItem(oldDossier.Id, null))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorItemExists);
            }
            AddItem(oldDossier, null, DisposalConst.REASON_DUPLICATE, BuildDuplicateReason(newDossier), userId, GetVietnamTime());
        }

        // Quét hằng năm (job 01/01) và nút Quét ngay: hồ sơ hết hạn → Xem xét hủy + dòng cả hồ sơ; bù dòng cho hồ sơ Xem xét hủy do trùng
        // chưa có dòng; tài liệu có thời hạn riêng đã hết hạn → dòng tài liệu, không đổi trạng thái. Mỗi hồ sơ một lần lưu, chạy lại không đưa trùng.
        // Giữ lại chỉ hiệu lực cho danh mục năm đó: dòng đã Giữ lại của danh mục năm nay thì bỏ qua, của năm trước thì đưa lại kèm lý do giữ lại
        public async Task<DisposalScanResultDto> ScanExpired()
        {
            var userId = _requestContext.UserId ?? AuditLogConstants.SYSTEM_USER;
            var now = GetVietnamTime();
            // Hết hạn tới hết năm trước: hồ sơ ExpiryYear 2025 vào danh mục từ 01/01/2026
            var lastYear = now.Year - 1;
            var result = new DisposalScanResultDto { ListYear = now.Year };
            _logger.LogInformation($"{nameof(ScanExpired)} listYear={result.ListYear}, userId={userId}");
            var dossierCodeGroup = FindMaintenanceCodeGroup(PackageSchemaConst.METADATA_PACKAGE);
            var documentCodeGroup = FindMaintenanceCodeGroup(PackageSchemaConst.METADATA_TEXT);
            var codeNames = _packageConfigService.FindCodeNames(new[] { dossierCodeGroup, documentCodeGroup }.OfType<string>().Distinct().ToList());

            var retainedThisYear = _khoDbContext.DisposalListItems.Where(i => i.Status == DisposalConst.STATUS_RETAINED && i.ListYear == result.ListYear);

            var expiredDossierIds = _khoDbContext.ArchiveDossiers
                .Where(d => d.Status == ArchiveConst.STATUS_ACTIVE && d.ExpiryYear != null && d.ExpiryYear <= lastYear
                    && !retainedThisYear.Any(i => i.DossierId == d.Id && i.DocumentId == null))
                .OrderBy(d => d.Id).Select(d => d.Id).ToList();
            foreach (var dossierId in expiredDossierIds)
            {
                var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == dossierId);
                if (dossier.Status != ArchiveConst.STATUS_ACTIVE || HasOpenItem(dossier.Id, null))
                {
                    continue;
                }
                var reasonText = String.Format(DisposalConst.EXPIRED_REASON_FORMAT,
                    _packageConfigService.FindCodeName(codeNames, dossierCodeGroup, dossier.Maintenance) ?? dossier.Maintenance, dossier.ExpiryYear);
                reasonText = AppendRetainedReason(reasonText, dossier.Id, null);
                dossier.Status = ArchiveConst.STATUS_DISPOSAL_REVIEW;
                dossier.ModifiedBy = userId;
                dossier.ModifiedDate = now;
                AddItem(dossier, null, DisposalConst.REASON_EXPIRED, reasonText, userId, now);
                _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_APPRAISAL,
                    String.Format(DisposalConst.EVENT_EXPIRED_FORMAT, result.ListYear, reasonText), PreservationEventConst.OUTCOME_SUCCESS, userId);
                _searchIndexService.Enqueue(dossier.Id);
                _khoDbContext.SaveChanges();
                result.ExpiredDossierCount++;
            }

            // Hồ sơ Xem xét hủy do trùng lặp có từ trước khi có danh mục: bù dòng Trùng lặp
            var unlistedDuplicateIds = _khoDbContext.ArchiveDossiers
                .Where(d => d.Status == ArchiveConst.STATUS_DISPOSAL_REVIEW
                    && !_khoDbContext.DisposalListItems.Any(i => i.DossierId == d.Id && i.DocumentId == null && i.Status == DisposalConst.STATUS_REVIEW)
                    && !retainedThisYear.Any(i => i.DossierId == d.Id && i.DocumentId == null))
                .OrderBy(d => d.Id).Select(d => d.Id).ToList();
            foreach (var dossierId in unlistedDuplicateIds)
            {
                var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == dossierId);
                var replacement = _khoDbContext.ArchiveDossiers
                    .Where(d => d.DuplicateOfId == dossier.Id && d.DuplicateDecision == ArchiveConst.DUPLICATE_DECISION_REPLACE && d.Status == ArchiveConst.STATUS_ACTIVE)
                    .OrderByDescending(d => d.DecidedDate).FirstOrDefault()
                    ?? _khoDbContext.ArchiveDossiers.FirstOrDefault(d => d.FileCode == dossier.FileCode && d.Status == ArchiveConst.STATUS_ACTIVE);
                var reasonText = replacement != null ? BuildDuplicateReason(replacement) : String.Format(DisposalConst.DUPLICATE_REASON_UNKNOWN_FORMAT, dossier.FileCode);
                AddItem(dossier, null, DisposalConst.REASON_DUPLICATE, AppendRetainedReason(reasonText, dossier.Id, null), userId, now);
                _khoDbContext.SaveChanges();
                result.DuplicateDossierCount++;
            }

            // Tài liệu có thời hạn riêng (khác 01 Vĩnh viễn, có số năm) của hồ sơ Đang lưu: năm ban hành + số năm ≤ năm trước
            var maintenanceCodes = ArchiveConst.MAINTENANCE_YEARS.Keys.ToList();
            var expiredDocuments = (from x in _khoDbContext.ArchiveDocuments
                                    join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                                    join m in _khoDbContext.ArchiveDocumentDatas on x.Id equals m.DocumentId
                                    join mf in _khoDbContext.DocumentFields.IgnoreQueryFilters() on m.FieldId equals mf.Id
                                    join v in _khoDbContext.ArchiveDocumentDatas on x.Id equals v.DocumentId
                                    join vf in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals vf.Id
                                    where d.Status == ArchiveConst.STATUS_ACTIVE && !x.Deleted
                                        && mf.Code == ArchiveConst.ELEMENT_MAINTENANCE && maintenanceCodes.Contains(m.Value)
                                        && vf.Code == ArchiveConst.ELEMENT_ISSUED_DATE && v.DateValue != null
                                        && !_khoDbContext.DisposalListItems.Any(i => i.DocumentId == x.Id && i.Status == DisposalConst.STATUS_REVIEW)
                                        && !retainedThisYear.Any(i => i.DocumentId == x.Id)
                                    select new { x.Id, x.DossierId, Maintenance = m.Value, IssuedDate = v.DateValue!.Value })
                                   .AsEnumerable()
                                   .Select(x => new { x.Id, x.DossierId, x.Maintenance, ExpiryYear = x.IssuedDate.Year + ArchiveConst.MAINTENANCE_YEARS[x.Maintenance] })
                                   .Where(x => x.ExpiryYear <= lastYear)
                                   .GroupBy(x => x.Id).Select(g => g.First())
                                   .ToList();
            foreach (var group in expiredDocuments.GroupBy(x => x.DossierId).OrderBy(g => g.Key))
            {
                var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == group.Key);
                foreach (var document in group.OrderBy(x => x.Id))
                {
                    var reasonText = String.Format(DisposalConst.EXPIRED_REASON_FORMAT,
                        _packageConfigService.FindCodeName(codeNames, documentCodeGroup, document.Maintenance) ?? document.Maintenance, document.ExpiryYear);
                    AddItem(dossier, document.Id, DisposalConst.REASON_EXPIRED, AppendRetainedReason(reasonText, dossier.Id, document.Id), userId, now);
                }
                _khoDbContext.SaveChanges();
                result.ExpiredDocumentCount += group.Count();
            }

            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_LIST_SCAN, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(DisposalConst.AUDIT_SCAN_FORMAT, result.ListYear, result.ExpiredDossierCount, result.ExpiredDocumentCount, result.DuplicateDossierCount),
                null, result, userId);
            _khoDbContext.SaveChanges();

            if (result.ExpiredDossierCount + result.ExpiredDocumentCount > 0)
            {
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_DISPOSAL_LIST_SCANNED,
                    RefType = DisposalConst.NOTIFY_REF_TYPE,
                    RefId = result.ListYear.ToString(CultureInfo.InvariantCulture),
                    UserIds = _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_DISPOSAL_LIST_UPDATE),
                    ActorUserId = _requestContext.UserId,
                    ExcludeActor = true,
                    Body = String.Format(DisposalConst.NOTIFY_BODY_FORMAT, result.ExpiredDossierCount, result.ExpiredDocumentCount, result.ListYear),
                });
            }
            return result;
        }

        // Bảng phẳng hồ sơ / tài liệu của một năm danh mục, dòng tài liệu nằm dưới hồ sơ chứa nó; CustomData.LastScanDate là lần quét gần nhất
        public PagingResult<GetListDisposalListItemDto> FindListPaging(FindPagingDisposalListDto dto)
        {
            _logger.LogInformation($"{nameof(FindListPaging)} dto={JsonSerializer.Serialize(dto)}");
            var year = dto.Year ?? GetVietnamTime().Year;
            var keyword = dto.Keyword;
            // Tài liệu đã huỷ bị xoá mềm nhưng dòng danh mục giữ vĩnh viễn nên vẫn nối tới văn bản đã xoá mềm
            var query = from i in _khoDbContext.DisposalListItems.IgnoreQueryFilters()
                        join d in _khoDbContext.ArchiveDossiers on i.DossierId equals d.Id
                        join x in _khoDbContext.ArchiveDocuments on i.DocumentId equals (int?)x.Id into documents
                        from x in documents.DefaultIfEmpty()
                        where !i.Deleted && !d.Deleted && i.ListYear == year
                            && (dto.Reason == null || i.Reason == dto.Reason)
                            && (dto.Status == null || i.Status == dto.Status)
                            && (String.IsNullOrEmpty(keyword) || d.FileCode.Contains(keyword) || d.Title.Contains(keyword) || (x != null && x.DocId.Contains(keyword)))
                        orderby d.FileCode, i.DocumentId == null ? 0 : 1, x != null ? x.OrderNo : 0, i.Id
                        select i;
            var items = FindItemViews(query.Paging(dto).ToList());
            var total = query.Count();
            var reviewItemIds = items.Where(i => i.Status == DisposalConst.STATUS_REVIEW).Select(i => i.Id).ToList();
            var proposals = (from i in _khoDbContext.DisposalProposalItems
                             join p in _khoDbContext.DisposalProposals on i.ProposalId equals p.Id
                             where reviewItemIds.Contains(i.ListItemId) && p.Status != DisposalProposalConst.STATUS_COMPLETED
                             select new { i.ListItemId, p.Id, p.Code }).ToDictionary(p => p.ListItemId);
            foreach (var item in items)
            {
                var proposal = proposals.GetValueOrDefault(item.Id);
                item.ProposalId = proposal?.Id;
                item.ProposalCode = proposal?.Code;
            }
            var lastScanDate = _khoDbContext.AuditLogs.Where(l => l.Action == AuditLogConstants.ACTION_DISPOSAL_LIST_SCAN)
                .OrderByDescending(l => l.CreatedDate).Select(l => (DateTime?)l.CreatedDate).FirstOrDefault();
            return new PagingResult<GetListDisposalListItemDto> { Items = items, TotalItems = total, CustomData = new { LastScanDate = lastScanDate } };
        }

        // Dựng dòng hiển thị theo đúng thứ tự truyền vào: mã, tiêu đề, thời hạn, số trang theo cấp hồ sơ / tài liệu, kèm cảnh báo
        public List<GetListDisposalListItemDto> FindItemViews(List<DisposalListItem> listItems)
        {
            _logger.LogInformation($"{nameof(FindItemViews)} count={listItems.Count}");
            var dossierIds = listItems.Select(i => i.DossierId).Distinct().ToList();
            var documentIds = listItems.Where(i => i.DocumentId != null).Select(i => i.DocumentId!.Value).ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id))
                .Select(d => new
                {
                    d.Id,
                    d.FileCode,
                    d.Title,
                    d.Maintenance,
                    d.NumberOfPage,
                    DocumentCount = _khoDbContext.ArchiveDocuments.Count(c => c.DossierId == d.Id),
                }).ToDictionary(d => d.Id);
            var docIds = _khoDbContext.ArchiveDocuments.IgnoreQueryFilters().Where(x => documentIds.Contains(x.Id))
                .Select(x => new { x.Id, x.DocId }).ToDictionary(x => x.Id, x => x.DocId);
            var documentValues = FindDocumentValues(documentIds);
            var dossierCodeGroup = FindMaintenanceCodeGroup(PackageSchemaConst.METADATA_PACKAGE);
            var documentCodeGroup = FindMaintenanceCodeGroup(PackageSchemaConst.METADATA_TEXT);
            var codeNames = _packageConfigService.FindCodeNames(new[] { dossierCodeGroup, documentCodeGroup }.OfType<string>().Distinct().ToList());
            var warnings = FindWarnings(listItems);
            return listItems.Select(listItem =>
            {
                var item = new GetListDisposalListItemDto
                {
                    Id = listItem.Id,
                    ListYear = listItem.ListYear,
                    DossierId = listItem.DossierId,
                    DocumentId = listItem.DocumentId,
                    Reason = listItem.Reason,
                    ReasonName = DisposalConst.REASON_NAMES.GetValueOrDefault(listItem.Reason, String.Empty),
                    ReasonText = listItem.ReasonText,
                    Note = listItem.Note,
                    Status = listItem.Status,
                    StatusName = DisposalConst.STATUS_NAMES.GetValueOrDefault(listItem.Status, String.Empty),
                    HandleNote = listItem.HandleNote,
                    HandledDate = listItem.HandledDate,
                    Warnings = warnings.GetValueOrDefault(listItem.Id) ?? [],
                };
                if (listItem.DocumentId == null)
                {
                    var dossier = dossiers[listItem.DossierId];
                    item.Level = DisposalConst.LEVEL_DOSSIER;
                    item.Code = dossier.FileCode;
                    item.Title = dossier.Title;
                    item.Maintenance = dossier.Maintenance;
                    item.MaintenanceName = _packageConfigService.FindCodeName(codeNames, dossierCodeGroup, dossier.Maintenance);
                    item.DocumentCount = dossier.DocumentCount;
                    item.NumberOfPage = dossier.NumberOfPage;
                }
                else
                {
                    var values = documentValues.GetValueOrDefault(listItem.DocumentId.Value) ?? [];
                    item.Level = DisposalConst.LEVEL_DOCUMENT;
                    item.Code = docIds.GetValueOrDefault(listItem.DocumentId.Value) ?? String.Empty;
                    item.Title = BuildDocumentTitle(values);
                    item.Maintenance = values.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE);
                    item.MaintenanceName = _packageConfigService.FindCodeName(codeNames, documentCodeGroup, item.Maintenance);
                    item.NumberOfPage = int.TryParse(values.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE), NumberStyles.None, CultureInfo.InvariantCulture, out var pages)
                        ? pages : null;
                }
                return item;
            }).ToList();
        }

        // Các năm đã có danh mục, mới → cũ; luôn có năm hiện tại
        public List<int> FindListYears()
        {
            _logger.LogInformation($"{nameof(FindListYears)}");
            var currentYear = GetVietnamTime().Year;
            return _khoDbContext.DisposalListItems.Select(i => i.ListYear).Distinct().ToList()
                .Append(currentYear).Distinct().OrderByDescending(y => y).ToList();
        }

        // Sửa ghi chú (TT05 Đ48.5) của dòng còn Xem xét hủy; để trống là xoá ghi chú
        public void UpdateNote(int itemId, UpdateDisposalNoteDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(UpdateNote)} itemId={itemId}, dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var item = FindReviewItem(itemId);
            var note = (dto.Note ?? String.Empty).Trim();
            if (note.Length > DisposalConst.NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(DisposalConst.NOTE_TOO_LONG_FORMAT, DisposalConst.NOTE_MAX_LENGTH));
            }
            var oldNote = item.Note;
            item.Note = note.Length > 0 ? note : null;
            item.ModifiedBy = userId;
            item.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_LIST_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DisposalConst.AUDIT_NOTE_FORMAT, FindItemCode(item)), new { Note = oldNote }, new { item.Note });
            _khoDbContext.SaveChanges();
        }

        // Dữ liệu hộp gia hạn: chỉ dòng hết hạn còn Xem xét hủy; thời hạn chọn được là các thời hạn dài hơn hiện tại
        // (tài liệu không dài hơn hồ sơ); kèm các trường bắt buộc còn thiếu mà lần sửa hồ sơ / văn bản sẽ đòi
        public DisposalExtendFormDto FindExtendForm(int itemId)
        {
            _logger.LogInformation($"{nameof(FindExtendForm)} itemId={itemId}");
            var item = FindExtendableItem(itemId);
            var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == item.DossierId);
            var form = new DisposalExtendFormDto { Id = item.Id };
            string? codeGroup;
            if (item.DocumentId == null)
            {
                var schemaFields = FindSchemaFields(PackageSchemaConst.METADATA_PACKAGE);
                codeGroup = schemaFields.FirstOrDefault(f => f.ElementName == ArchiveConst.ELEMENT_MAINTENANCE)?.CodeGroup;
                form.Level = DisposalConst.LEVEL_DOSSIER;
                form.Code = dossier.FileCode;
                form.Title = dossier.Title;
                form.Maintenance = dossier.Maintenance;
                form.ExpiryYear = dossier.ExpiryYear;
                form.MaintenanceOptions = FindLongerMaintenances(codeGroup, dossier.Maintenance, null);
                var values = _packageConfigService.BuildDossierElementValues(dossier);
                var missingFields = schemaFields
                    .Where(f => ArchiveEditLogConst.DOSSIER_REQUIRED_ELEMENTS.Contains(f.ElementName) && f.ElementName != ArchiveConst.ELEMENT_MAINTENANCE
                        && values.GetValueOrDefault(f.ElementName, String.Empty).Length == 0)
                    .ToList();
                var optionsByGroup = FindCodeOptions(missingFields.Where(f => f.CodeGroup != null).Select(f => f.CodeGroup!).Distinct().ToList());
                form.MissingFields = missingFields.Select(f => new DisposalMissingFieldDto
                {
                    Element = f.ElementName,
                    Label = f.DisplayName,
                    DataType = f.DataType,
                    Options = f.CodeGroup != null ? optionsByGroup.GetValueOrDefault(f.CodeGroup) ?? [] : [],
                }).ToList();
            }
            else
            {
                codeGroup = FindMaintenanceCodeGroup(PackageSchemaConst.METADATA_TEXT);
                var document = _khoDbContext.ArchiveDocuments.First(x => x.Id == item.DocumentId);
                var values = FindDocumentValues([document.Id]).GetValueOrDefault(document.Id) ?? [];
                var issuedYear = FindIssuedYear(document.Id);
                form.Level = DisposalConst.LEVEL_DOCUMENT;
                form.Code = document.DocId;
                form.Title = BuildDocumentTitle(values);
                form.Maintenance = values.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE);
                form.ExpiryYear = issuedYear != null && form.Maintenance != null && ArchiveConst.MAINTENANCE_YEARS.TryGetValue(form.Maintenance, out var years)
                    ? issuedYear + years : null;
                form.MaintenanceOptions = FindLongerMaintenances(codeGroup, form.Maintenance, dossier.Maintenance);
                var requiredFields = _packageConfigService.GetVerifyConfig(ArchiveConst.KIND_SIP_PACKAGE_TYPES[dossier.Kind], [PackageSchemaConst.METADATA_TEXT])
                    .Schemas.First().Fields.Where(f => f.Requirement == PackageSchemaFieldConst.REQUIRED).ToDictionary(f => f.ElementName);
                form.MissingFields = _khoDbContext.DocumentFields
                    .Where(f => f.DocumentTypeId == document.DocumentTypeId && f.Source == DocumentTypeConst.SOURCE_TT05 && requiredFields.Keys.Contains(f.Code)
                        && !_khoDbContext.ArchiveDocumentDatas.Any(v => v.DocumentId == document.Id && v.FieldId == f.Id && v.Value != String.Empty))
                    .Select(f => f.Code).AsEnumerable()
                    .Select(code => new DisposalMissingFieldDto { Element = code, Label = requiredFields[code].DisplayName, DataType = requiredFields[code].DataType })
                    .ToList();
            }
            form.MaintenanceName = form.Maintenance != null
                ? _packageConfigService.FindCodeName(_packageConfigService.FindCodeNames(codeGroup != null ? [codeGroup] : []), codeGroup, form.Maintenance)
                : null;
            return form;
        }

        // Gia hạn = đánh giá lại (NĐ 113 Đ18): chỉ dòng hết hạn, thời hạn mới dài hơn và còn hiệu lực sau năm nay, lý do bắt buộc.
        // Hồ sơ về Đang lưu rồi sửa thời hạn qua đường sửa hồ sơ chung (lịch sử sửa, PREMIS, AIP) trong cùng một lần lưu; tài liệu sửa qua
        // đường sửa văn bản. Dòng → Đã gia hạn
        public void ExtendItem(int itemId, ExtendDisposalItemDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(ExtendItem)} itemId={itemId}, dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorReasonRequired);
            }
            if (reason.Length > DisposalConst.HANDLE_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, DisposalConst.HANDLE_NOTE_MAX_LENGTH));
            }
            var item = FindExtendableItem(itemId);
            var maintenance = (dto.Maintenance ?? String.Empty).Trim();
            var currentYear = GetVietnamTime().Year;
            var editReason = String.Format(DisposalConst.EXTEND_EDIT_REASON_FORMAT, reason);
            if (item.DocumentId == null)
            {
                var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == item.DossierId);
                if (dossier.Status != ArchiveConst.STATUS_DISPOSAL_REVIEW)
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorItemNotReview);
                }
                EnsureLongerMaintenance(dossier.Maintenance, maintenance);
                var values = _packageConfigService.BuildDossierElementValues(dossier);
                // Chỉ nhận giá trị cho trường bắt buộc đang trống, không sửa trường khác qua đường gia hạn
                foreach (var (element, value) in dto.Values)
                {
                    if (ArchiveEditLogConst.DOSSIER_REQUIRED_ELEMENTS.Contains(element) && element != ArchiveConst.ELEMENT_MAINTENANCE
                        && values.GetValueOrDefault(element, String.Empty).Length == 0)
                    {
                        values[element] = (value ?? String.Empty).Trim();
                    }
                }
                values[ArchiveConst.ELEMENT_MAINTENANCE] = maintenance;
                // Ngày kết thúc còn trống thì để lần sửa hồ sơ báo thiếu trường
                if (ArchiveConst.MAINTENANCE_YEARS.TryGetValue(maintenance, out var years)
                    && DateTime.TryParseExact(values.GetValueOrDefault(ArchiveConst.ELEMENT_END_DATE), ArchiveConst.DATE_VALUE_FORMAT, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var endDate)
                    && endDate.Year + years <= currentYear)
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorExpiryNotAfterCurrentYear);
                }
                if (_khoDbContext.ArchiveDossiers.Any(d => d.FileCode == dossier.FileCode && d.Status == ArchiveConst.STATUS_ACTIVE && d.Id != dossier.Id))
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorActiveFileCodeExists);
                }
                MarkHandled(item, DisposalConst.STATUS_EXTENDED, reason, userId, GetVietnamTime());
                // Sửa hồ sơ chỉ cho hồ sơ Đang lưu: đổi trạng thái trên entity đang theo dõi trước, lần sửa lưu cả hai
                dossier.Status = ArchiveConst.STATUS_ACTIVE;
                _archiveEditService.UpdateDossier(new UpdateArchiveDossierDto
                {
                    Id = dossier.Id,
                    Title = values.GetValueOrDefault(ArchiveConst.ELEMENT_TITLE),
                    StartDate = values.GetValueOrDefault(ArchiveConst.ELEMENT_START_DATE),
                    EndDate = values.GetValueOrDefault(ArchiveConst.ELEMENT_END_DATE),
                    Language = values.GetValueOrDefault(ArchiveConst.ELEMENT_LANGUAGE),
                    Keyword = values.GetValueOrDefault(ArchiveConst.ELEMENT_KEYWORD),
                    NumberOfPaper = values.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAPER),
                    Maintenance = maintenance,
                    Mode = values.GetValueOrDefault(ArchiveConst.ELEMENT_MODE),
                    Format = values.GetValueOrDefault(ArchiveConst.ELEMENT_FORMAT),
                    InforSign = values.GetValueOrDefault(ArchiveConst.ELEMENT_INFOR_SIGN),
                    ConfidenceLevel = values.GetValueOrDefault(ArchiveConst.ELEMENT_CONFIDENCE_LEVEL),
                    PaperFileCode = values.GetValueOrDefault(ArchiveConst.ELEMENT_PAPER_FILE_CODE),
                    Description = values.GetValueOrDefault(ArchiveConst.ELEMENT_DESCRIPTION),
                    Reason = editReason,
                });
            }
            else
            {
                var documentId = item.DocumentId.Value;
                var currentMaintenance = FindDocumentValues([documentId]).GetValueOrDefault(documentId)?.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE);
                EnsureLongerMaintenance(currentMaintenance, maintenance);
                var issuedYear = FindIssuedYear(documentId);
                if (ArchiveConst.MAINTENANCE_YEARS.TryGetValue(maintenance, out var years) && issuedYear != null && issuedYear + years <= currentYear)
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorExpiryNotAfterCurrentYear);
                }
                MarkHandled(item, DisposalConst.STATUS_EXTENDED, reason, userId, GetVietnamTime());
                _archiveEditService.UpdateDocument(new UpdateArchiveDocumentDto
                {
                    Id = documentId,
                    Values = new Dictionary<string, string?> { [ArchiveConst.ELEMENT_MAINTENANCE] = maintenance },
                    Reason = editReason,
                });
            }
        }

        // Giữ lại (NĐ 113 Đ20.3): chỉ dòng hết hạn, lý do bắt buộc, không đổi thời hạn; dòng → Giữ lại, hồ sơ của dòng cả hồ sơ về Đang lưu
        public void Retain(int itemId, RetainDisposalItemDto dto)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Retain)} itemId={itemId}, dto={JsonSerializer.Serialize(dto)}, userId={userId}");
            var reason = (dto.Reason ?? String.Empty).Trim();
            if (reason.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorReasonRequired);
            }
            if (reason.Length > DisposalConst.HANDLE_NOTE_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(ArchiveConst.REASON_TOO_LONG_FORMAT, DisposalConst.HANDLE_NOTE_MAX_LENGTH));
            }
            var item = FindReviewItem(itemId);
            if (item.Reason == DisposalConst.REASON_DUPLICATE)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorDuplicateNotRetainable);
            }
            EnsureNotInProposal(item.Id);
            var now = GetVietnamTime();
            if (item.DocumentId == null)
            {
                var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == item.DossierId);
                if (dossier.Status != ArchiveConst.STATUS_DISPOSAL_REVIEW)
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorItemNotReview);
                }
                if (_khoDbContext.ArchiveDossiers.Any(d => d.FileCode == dossier.FileCode && d.Status == ArchiveConst.STATUS_ACTIVE && d.Id != dossier.Id))
                {
                    throw new UserFriendlyException(ErrorCodes.DisposalErrorActiveFileCodeExists);
                }
                ReactivateDossier(dossier, String.Format(DisposalConst.RETAIN_REASON_FORMAT, reason), userId, now);
            }
            ApplyRetain(item, reason, userId, now);
            _khoDbContext.SaveChanges();
        }

        // Dòng cơ quan quản lý nhà nước không đồng ý huỷ → Giữ lại, lý do là ý kiến thẩm định. Hồ sơ hết hạn về Đang lưu; hồ sơ trùng lặp hoặc
        // mã đang có hồ sơ khác Đang lưu thì vẫn Xem xét hủy, năm sau quét đưa lại. Không SaveChanges, lưu cùng kết quả thẩm định
        public void RetainByAppraisal(DisposalListItem item, string opinion)
        {
            var userId = getCurrentUserId();
            _logger.LogInformation($"{nameof(RetainByAppraisal)} itemId={item.Id}, userId={userId}");
            var now = GetVietnamTime();
            if (item.DocumentId == null && item.Reason != DisposalConst.REASON_DUPLICATE)
            {
                var dossier = _khoDbContext.ArchiveDossiers.First(d => d.Id == item.DossierId);
                // Cùng lượt thẩm định có thể vừa đưa hồ sơ cùng mã về Đang lưu mà chưa lưu nên xem cả bản đang theo dõi
                var hasActive = _khoDbContext.ArchiveDossiers.Any(d => d.FileCode == dossier.FileCode && d.Status == ArchiveConst.STATUS_ACTIVE && d.Id != dossier.Id)
                    || _khoDbContext.ArchiveDossiers.Local.Any(d => d.FileCode == dossier.FileCode && d.Status == ArchiveConst.STATUS_ACTIVE && d.Id != dossier.Id);
                if (dossier.Status == ArchiveConst.STATUS_DISPOSAL_REVIEW && !hasActive)
                {
                    ReactivateDossier(dossier, String.Format(DisposalConst.RETAIN_REASON_FORMAT, opinion), userId, now);
                }
            }
            ApplyRetain(item, opinion, userId, now);
        }

        // Cảnh báo của các dòng Xem xét hủy (NĐ 113 Đ20.3): tài liệu thuộc hồ sơ Đang lưu chưa hết hạn; tệp là bản gốc mà hồ sơ Đang lưu khác
        // cùng dùng. Trả dòng → danh sách cảnh báo, dòng không có cảnh báo thì không có khoá
        public Dictionary<int, List<DisposalWarningDto>> FindWarnings(List<DisposalListItem> listItems)
        {
            _logger.LogInformation($"{nameof(FindWarnings)} count={listItems.Count}");
            var result = new Dictionary<int, List<DisposalWarningDto>>();
            var reviewItems = listItems.Where(i => i.Status == DisposalConst.STATUS_REVIEW).ToList();
            if (reviewItems.Count == 0)
            {
                return result;
            }
            void AddWarning(int itemId, int type, string text)
            {
                if (!result.TryGetValue(itemId, out var warnings))
                {
                    result[itemId] = warnings = [];
                }
                warnings.Add(new DisposalWarningDto { Type = type, Text = text });
            }
            var currentYear = GetVietnamTime().Year;
            var dossierIds = reviewItems.Select(i => i.DossierId).Distinct().ToList();
            var unexpiredCodes = _khoDbContext.ArchiveDossiers
                .Where(d => dossierIds.Contains(d.Id) && d.Status == ArchiveConst.STATUS_ACTIVE && (d.ExpiryYear == null || d.ExpiryYear >= currentYear))
                .Select(d => new { d.Id, d.FileCode }).ToDictionary(d => d.Id, d => d.FileCode);
            var sharedFiles = (from l in _khoDbContext.DocumentFileLinks
                               join x in _khoDbContext.ArchiveDocuments on new { l.FondsId, l.Sha256 } equals new { x.FondsId, x.Sha256 }
                               join d in _khoDbContext.ArchiveDossiers on x.DossierId equals d.Id
                               where dossierIds.Contains(l.OriginalDossierId) && d.Id != l.OriginalDossierId && d.Status == ArchiveConst.STATUS_ACTIVE
                               select new { l.OriginalDossierId, l.OriginalDocumentId, d.FileCode }).ToList();
            foreach (var item in reviewItems)
            {
                if (item.DocumentId != null && unexpiredCodes.TryGetValue(item.DossierId, out var dossierCode))
                {
                    AddWarning(item.Id, DisposalConst.WARNING_DOSSIER_NOT_EXPIRED, String.Format(DisposalConst.WARNING_DOSSIER_NOT_EXPIRED_FORMAT, dossierCode));
                }
                var fileCodes = sharedFiles
                    .Where(s => s.OriginalDossierId == item.DossierId && (item.DocumentId == null || s.OriginalDocumentId == item.DocumentId))
                    .Select(s => s.FileCode).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();
                if (fileCodes.Count > 0)
                {
                    var text = String.Join(DisposalConst.WARNING_SEPARATOR, fileCodes.Take(DisposalConst.WARNING_DOSSIER_LIMIT));
                    if (fileCodes.Count > DisposalConst.WARNING_DOSSIER_LIMIT)
                    {
                        text = String.Format(DisposalConst.WARNING_MORE_FORMAT, text, fileCodes.Count - DisposalConst.WARNING_DOSSIER_LIMIT);
                    }
                    AddWarning(item.Id, DisposalConst.WARNING_ORIGINAL_FILE, String.Format(DisposalConst.WARNING_ORIGINAL_FILE_FORMAT, text));
                }
            }
            return result;
        }

        // Dựng DOCX mẫu DM_HETGT (TT05 Đ48.4a) của một năm từ các dòng Xem xét hủy mỗi lần tải, không lưu tệp; không có thuyết minh.
        // Tài liệu của hồ sơ đã có dòng cả hồ sơ không in riêng để danh mục không kê hai lần
        public ExportFileDto ExportList(ExportDisposalListDto dto)
        {
            _logger.LogInformation($"{nameof(ExportList)} dto={JsonSerializer.Serialize(dto)}");
            var symbolNo = (dto.SymbolNo ?? String.Empty).Trim();
            var placeName = (dto.PlaceName ?? String.Empty).Trim();
            if (symbolNo.Length == 0 || placeName.Length == 0)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorExportInfoRequired);
            }
            if (symbolNo.Length > DisposalConst.EXPORT_TEXT_MAX_LENGTH || placeName.Length > DisposalConst.EXPORT_TEXT_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(DisposalConst.EXPORT_TEXT_TOO_LONG_FORMAT, DisposalConst.EXPORT_TEXT_MAX_LENGTH));
            }
            var rows = (from i in _khoDbContext.DisposalListItems
                        join d in _khoDbContext.ArchiveDossiers on i.DossierId equals d.Id
                        join x in _khoDbContext.ArchiveDocuments on i.DocumentId equals (int?)x.Id into documents
                        from x in documents.DefaultIfEmpty()
                        where i.ListYear == dto.Year && i.Status == DisposalConst.STATUS_REVIEW
                        orderby d.FileCode, x != null ? x.OrderNo : 0, i.Id
                        select new
                        {
                            i.DossierId,
                            i.DocumentId,
                            i.ReasonText,
                            i.Note,
                            d.FileCode,
                            d.Title,
                            d.Maintenance,
                            d.NumberOfPage,
                            DocumentCount = _khoDbContext.ArchiveDocuments.Count(c => c.DossierId == d.Id),
                            DocId = x != null ? x.DocId : null,
                            d.FondsId,
                        }).ToList();
            var dossierRows = rows.Where(r => r.DocumentId == null).ToList();
            var listedDossierIds = dossierRows.Select(r => r.DossierId).ToHashSet();
            var documentRows = rows.Where(r => r.DocumentId != null && !listedDossierIds.Contains(r.DossierId)).ToList();
            var documentValues = FindDocumentValues(documentRows.Select(r => r.DocumentId!.Value).ToList());
            var dossierCodeGroup = FindMaintenanceCodeGroup(PackageSchemaConst.METADATA_PACKAGE);
            var documentCodeGroup = FindMaintenanceCodeGroup(PackageSchemaConst.METADATA_TEXT);
            var codeNames = _packageConfigService.FindCodeNames(new[] { dossierCodeGroup, documentCodeGroup }.OfType<string>().Distinct().ToList());
            var fondsIds = rows.Select(r => r.FondsId).Distinct().ToList();
            var fondsNames = _khoDbContext.Fonds.Where(f => fondsIds.Contains(f.Id)).OrderBy(f => f.Code).Select(f => f.Name).ToList();
            var data = new Dictionary<string, object?>
            {
                [FormTemplateConst.FIELD_SO_KY_HIEU] = symbolNo,
                [FormTemplateConst.FIELD_DIA_DANH] = placeName,
                [FormTemplateConst.FIELD_NGAY_LAP] = GetVietnamTime().Date,
                // Danh mục cả năm có thể gồm nhiều phông: ghi tên các phông, cách dấu chấm phẩy
                ["TenPhong"] = String.Join(DisposalConst.EXPORT_FONDS_SEPARATOR, fondsNames),
                ["DanhSachHoSo"] = dossierRows.Select((r, index) => new[]
                {
                    (index + 1).ToString(CultureInfo.InvariantCulture),
                    r.FileCode,
                    r.Title,
                    _packageConfigService.FindCodeName(codeNames, dossierCodeGroup, r.Maintenance) ?? r.Maintenance,
                    r.DocumentCount.ToString(CultureInfo.InvariantCulture),
                    r.NumberOfPage.ToString(CultureInfo.InvariantCulture),
                    r.ReasonText,
                    r.Note ?? String.Empty,
                }).ToList(),
                ["DanhSachTaiLieu"] = documentRows.Select((r, index) =>
                {
                    var values = documentValues.GetValueOrDefault(r.DocumentId!.Value) ?? [];
                    var maintenance = values.GetValueOrDefault(ArchiveConst.ELEMENT_MAINTENANCE);
                    return new[]
                    {
                        (index + 1).ToString(CultureInfo.InvariantCulture),
                        r.DocId ?? String.Empty,
                        BuildDocumentTitle(values),
                        _packageConfigService.FindCodeName(codeNames, documentCodeGroup, maintenance) ?? maintenance ?? String.Empty,
                        values.GetValueOrDefault(ArchiveConst.ELEMENT_NUMBER_OF_PAGE) ?? String.Empty,
                        r.ReasonText,
                        r.Note ?? String.Empty,
                    };
                }).ToList(),
            };
            return new ExportFileDto
            {
                FileName = String.Format(DisposalConst.EXPORT_FILE_NAME_FORMAT, dto.Year),
                ContentType = FormPdfConst.DOCX_CONTENT_TYPE,
                Content = _formTemplateService.RenderDocx(FormTemplateConst.CODE_DM_HETGT, data),
            };
        }

        // Thêm dòng Xem xét hủy; dòng cả hồ sơ mà hồ sơ có mã hồ sơ giấy thì điền sẵn ghi chú tài liệu giấy (TT05 Đ48.5)
        private void AddItem(ArchiveDossier dossier, int? documentId, int reason, string reasonText, string userId, DateTime now)
        {
            _khoDbContext.DisposalListItems.Add(new DisposalListItem
            {
                ListYear = now.Year,
                DossierId = dossier.Id,
                DocumentId = documentId,
                Reason = reason,
                ReasonText = reasonText.Length > DisposalConst.REASON_TEXT_MAX_LENGTH ? reasonText[..DisposalConst.REASON_TEXT_MAX_LENGTH] : reasonText,
                Note = documentId == null && !String.IsNullOrEmpty(dossier.PaperFileCode) ? String.Format(DisposalConst.PAPER_NOTE_FORMAT, dossier.PaperFileCode) : null,
                Status = DisposalConst.STATUS_REVIEW,
                CreatedBy = userId,
                CreatedDate = now,
            });
        }

        private bool HasOpenItem(int dossierId, int? documentId)
        {
            return _khoDbContext.DisposalListItems.Any(i => i.DossierId == dossierId && i.DocumentId == documentId && i.Status == DisposalConst.STATUS_REVIEW);
        }

        private string BuildDuplicateReason(ArchiveDossier replacement)
        {
            var acceptedDate = _khoDbContext.Accessions.IgnoreQueryFilters().Where(a => a.Id == replacement.AccessionId).Select(a => a.CreatedDate).FirstOrDefault();
            return acceptedDate != null
                ? String.Format(DisposalConst.DUPLICATE_REASON_FORMAT, replacement.FileCode, acceptedDate)
                : String.Format(DisposalConst.DUPLICATE_REASON_UNKNOWN_FORMAT, replacement.FileCode);
        }

        private DisposalListItem FindReviewItem(int itemId)
        {
            var item = _khoDbContext.DisposalListItems.FirstOrDefault(i => i.Id == itemId) ?? throw new UserFriendlyException(ErrorCodes.DisposalErrorItemNotFound);
            if (item.Status != DisposalConst.STATUS_REVIEW)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorItemNotReview);
            }
            return item;
        }

        // Dòng trùng lặp chỉ chờ đề nghị huỷ, không gia hạn
        private DisposalListItem FindExtendableItem(int itemId)
        {
            var item = FindReviewItem(itemId);
            if (item.Reason == DisposalConst.REASON_DUPLICATE)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorDuplicateNotExtendable);
            }
            EnsureNotInProposal(item.Id);
            return item;
        }

        // Dòng đang nằm trong đề nghị huỷ chưa xong thì không gia hạn / giữ lại riêng: đề nghị đang chờ ý kiến trên chính dòng đó
        private void EnsureNotInProposal(int itemId)
        {
            var proposalCode = (from i in _khoDbContext.DisposalProposalItems
                                join p in _khoDbContext.DisposalProposals on i.ProposalId equals p.Id
                                where i.ListItemId == itemId && p.Status != DisposalProposalConst.STATUS_COMPLETED
                                select p.Code).FirstOrDefault();
            if (proposalCode != null)
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorItemInProposal, String.Format(DisposalConst.IN_PROPOSAL_FORMAT, proposalCode));
            }
        }

        // Dòng → Giữ lại kèm sự kiện xác định giá trị và nhật ký; trạng thái hồ sơ do người gọi quyết
        private void ApplyRetain(DisposalListItem item, string reason, string userId, DateTime now)
        {
            _preservationEventService.Add(item.DossierId, item.DocumentId == null ? PreservationEventConst.OBJECT_DOSSIER : PreservationEventConst.OBJECT_DOCUMENT,
                item.DocumentId ?? item.DossierId, PreservationEventConst.TYPE_APPRAISAL, String.Format(DisposalConst.RETAIN_REASON_FORMAT, reason), PreservationEventConst.OUTCOME_SUCCESS, userId);
            MarkHandled(item, DisposalConst.STATUS_RETAINED, reason, userId, now);
            AddAuditLog(AuditLogConstants.ACTION_DISPOSAL_LIST_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(DisposalConst.AUDIT_RETAIN_FORMAT, FindItemCode(item)), new { Status = DisposalConst.STATUS_REVIEW }, new { item.Status, item.HandleNote });
        }

        // Hồ sơ Xem xét hủy về Đang lưu mà không sửa đặc tả (đường sửa hồ sơ chung từ chối lần lưu không đổi trường nào): ghi một dòng
        // lịch sử sửa đổi trạng thái; AIP không đổi nên không bật AipOutdated
        private void ReactivateDossier(ArchiveDossier dossier, string reason, string userId, DateTime now)
        {
            var change = new ArchiveEditChangeDto
            {
                Field = ArchiveEditLogConst.STATUS_FIELD,
                Label = ArchiveEditLogConst.STATUS_LABEL,
                OldValue = dossier.Status.ToString(CultureInfo.InvariantCulture),
                NewValue = ArchiveConst.STATUS_ACTIVE.ToString(CultureInfo.InvariantCulture),
                OldText = ArchiveConst.STATUS_NAMES[dossier.Status],
                NewText = ArchiveConst.STATUS_NAMES[ArchiveConst.STATUS_ACTIVE],
            };
            dossier.Status = ArchiveConst.STATUS_ACTIVE;
            dossier.ModifiedBy = userId;
            dossier.ModifiedDate = now;
            _searchIndexService.Enqueue(dossier.Id);
            _khoDbContext.ArchiveEditLogs.Add(new ArchiveEditLog
            {
                TargetType = ArchiveEditLogConst.TARGET_DOSSIER,
                TargetId = dossier.Id,
                DossierId = dossier.Id,
                Kind = ArchiveEditLogConst.KIND_RETAIN,
                ChangesJson = JsonSerializer.Serialize(new[] { change }),
                Reason = reason.Length > ArchiveConst.DECISION_NOTE_MAX_LENGTH ? reason[..ArchiveConst.DECISION_NOTE_MAX_LENGTH] : reason,
                CreatedBy = userId,
                CreatedDate = now,
            });
        }

        // Dòng đưa lại vào danh mục sau khi đã Giữ lại: câu lý do nhắc năm và lý do của lần giữ lại gần nhất
        private string AppendRetainedReason(string reasonText, int dossierId, int? documentId)
        {
            var retained = _khoDbContext.DisposalListItems
                .Where(i => i.DossierId == dossierId && i.DocumentId == documentId && i.Status == DisposalConst.STATUS_RETAINED)
                .OrderByDescending(i => i.ListYear).ThenByDescending(i => i.Id).Select(i => new { i.ListYear, i.HandleNote }).FirstOrDefault();
            return retained == null ? reasonText : String.Format(DisposalConst.RETAINED_BEFORE_FORMAT, reasonText, retained.ListYear, retained.HandleNote);
        }

        private static void MarkHandled(DisposalListItem item, int status, string reason, string userId, DateTime now)
        {
            item.Status = status;
            item.HandledBy = userId;
            item.HandledDate = now;
            item.HandleNote = reason;
            item.ModifiedBy = userId;
            item.ModifiedDate = now;
        }

        // Thời hạn mới phải là mã có thứ tự và dài hơn mã hiện tại (01 Vĩnh viễn dài nhất)
        private static void EnsureLongerMaintenance(string? currentMaintenance, string newMaintenance)
        {
            var newRank = FindMaintenanceRank(newMaintenance);
            var currentRank = FindMaintenanceRank(currentMaintenance);
            if (newRank < 0 || (currentRank >= 0 && newRank >= currentRank))
            {
                throw new UserFriendlyException(ErrorCodes.DisposalErrorMaintenanceNotLonger);
            }
        }

        private static int FindMaintenanceRank(string? code)
        {
            return code == null ? -1 : ArchiveEditLogConst.MAINTENANCE_ORDER.ToList().IndexOf(code);
        }

        // Thời hạn dài hơn hiện tại; maxMaintenance (thời hạn hồ sơ) chặn tài liệu dài hơn hồ sơ chứa nó
        private List<DisposalCodeOptionDto> FindLongerMaintenances(string? codeGroup, string? currentMaintenance, string? maxMaintenance)
        {
            var currentRank = FindMaintenanceRank(currentMaintenance);
            var maxRank = FindMaintenanceRank(maxMaintenance);
            var names = codeGroup != null ? FindCodeOptions([codeGroup]).GetValueOrDefault(codeGroup) ?? [] : [];
            return ArchiveEditLogConst.MAINTENANCE_ORDER
                .Where(code => (currentRank < 0 || FindMaintenanceRank(code) < currentRank) && (maxRank < 0 || FindMaintenanceRank(code) >= maxRank))
                .Select(code => new DisposalCodeOptionDto { Code = code, Name = names.FirstOrDefault(n => n.Code == code)?.Name ?? code })
                .ToList();
        }

        private Dictionary<string, List<DisposalCodeOptionDto>> FindCodeOptions(List<string> codeGroups)
        {
            return _khoDbContext.PackageCodeValues.Where(c => codeGroups.Contains(c.CodeGroup))
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Code)
                .Select(c => new { c.CodeGroup, c.Code, c.Name }).AsEnumerable()
                .GroupBy(c => c.CodeGroup)
                .ToDictionary(g => g.Key, g => g.Select(c => new DisposalCodeOptionDto { Code = c.Code, Name = c.Name }).ToList());
        }

        private List<PackageSchemaField> FindSchemaFields(int metadataType)
        {
            return _packageConfigService.GetVerifyConfig(PackageConst.SIP_HOSO, [metadataType]).Schemas.First().Fields.OrderBy(f => f.SortOrder).ToList();
        }

        private string? FindMaintenanceCodeGroup(int metadataType)
        {
            return FindSchemaFields(metadataType).FirstOrDefault(f => f.ElementName == ArchiveConst.ELEMENT_MAINTENANCE)?.CodeGroup;
        }

        // Giá trị các thẻ dùng cho dòng tài liệu: văn bản → (mã trường → giá trị); tên loại lưu mã nên đổi sang tên theo bảng mã
        private Dictionary<int, Dictionary<string, string>> FindDocumentValues(List<int> documentIds)
        {
            if (documentIds.Count == 0)
            {
                return [];
            }
            List<string> codes = [ArchiveConst.ELEMENT_TYPE_NAME, ArchiveConst.ELEMENT_SUBJECT, ArchiveConst.ELEMENT_MAINTENANCE, ArchiveConst.ELEMENT_NUMBER_OF_PAGE];
            var values = (from v in _khoDbContext.ArchiveDocumentDatas
                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                          where documentIds.Contains(v.DocumentId) && codes.Contains(f.Code)
                          select new { v.DocumentId, f.Code, v.Value })
                         .AsEnumerable()
                         .GroupBy(v => v.DocumentId)
                         .ToDictionary(g => g.Key, g => g.GroupBy(v => v.Code).ToDictionary(c => c.Key, c => c.First().Value));
            var typeNameGroup = FindSchemaFields(PackageSchemaConst.METADATA_TEXT).FirstOrDefault(f => f.ElementName == ArchiveConst.ELEMENT_TYPE_NAME)?.CodeGroup;
            if (typeNameGroup != null)
            {
                var typeNames = _packageConfigService.FindCodeNames([typeNameGroup]);
                foreach (var documentValues in values.Values)
                {
                    if (_packageConfigService.FindCodeName(typeNames, typeNameGroup, documentValues.GetValueOrDefault(ArchiveConst.ELEMENT_TYPE_NAME)) is string typeName)
                    {
                        documentValues[ArchiveConst.ELEMENT_TYPE_NAME] = typeName;
                    }
                }
            }
            return values;
        }

        private int? FindIssuedYear(int documentId)
        {
            return (from v in _khoDbContext.ArchiveDocumentDatas
                    join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                    where v.DocumentId == documentId && f.Code == ArchiveConst.ELEMENT_ISSUED_DATE && v.DateValue != null
                    select (int?)v.DateValue!.Value.Year).FirstOrDefault();
        }
        private string FindItemCode(DisposalListItem item)
        {
            return item.DocumentId != null
                ? _khoDbContext.ArchiveDocuments.Where(x => x.Id == item.DocumentId).Select(x => x.DocId).First()
                : _khoDbContext.ArchiveDossiers.Where(d => d.Id == item.DossierId).Select(d => d.FileCode).First();
        }


        // Tên loại và trích yếu nội dung (TT05 Đ48.4c)
        private static string BuildDocumentTitle(Dictionary<string, string> values)
        {
            return String.Join(DisposalConst.TITLE_SEPARATOR, new[] { values.GetValueOrDefault(ArchiveConst.ELEMENT_TYPE_NAME), values.GetValueOrDefault(ArchiveConst.ELEMENT_SUBJECT) }
                .Where(v => !String.IsNullOrWhiteSpace(v)));
        }
    }
}
