using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using kho.be.applications.Module.Usage.Dtos.UsageRequest;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Submission.Entities;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Implements
{
    // Phiếu yêu cầu đọc / sao: độc giả lập, viên chức xét từng dòng, dòng có điều kiện trình QLNN, Lãnh đạo duyệt theo đợt (TT05 Đ35–39, TT06 Đ21)
    public class UsageRequestService : BaseService, IUsageRequestService
    {
        private static readonly string[] StaffPermissions =
            [PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE, PermissionConstants.FUNCTION_INFO_APPROVE];
        private static readonly string[] StatePermissions = [PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE];
        // Kiểm chữ ký đầu tệp vì đuôi tệp do người gửi đặt
        private static readonly IReadOnlyDictionary<string, byte[]> EvidenceSignatures = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = Encoding.ASCII.GetBytes("%PDF-"),
            [".jpg"] = [0xFF, 0xD8, 0xFF],
            [".jpeg"] = [0xFF, 0xD8, 0xFF],
            [".png"] = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A],
        };

        private readonly IPermissionService _permissionService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IWorkingDayService _workingDayService;
        private readonly INotificationService _notificationService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IArchiveSearchService _archiveSearchService;
        private readonly IUsageCopyService _usageCopyService;

        public UsageRequestService(KhoDbContext khoDbContext, IMapper mapper, ILogger<UsageRequestService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService, IBusinessRuleService businessRuleService, IWorkingDayService workingDayService, INotificationService notificationService,
            IFileStorageExternal fileStorageExternal, IArchiveSearchService archiveSearchService, IUsageCopyService usageCopyService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _businessRuleService = businessRuleService;
            _workingDayService = workingDayService;
            _notificationService = notificationService;
            _fileStorageExternal = fileStorageExternal;
            _archiveSearchService = archiveSearchService;
            _usageCopyService = usageCopyService;
        }

        // Độc giả gửi giỏ thành phiếu Chờ xét; hạn xét = ngày nhận + số ngày làm việc lớn nhất của các dòng (TT06 Đ25)
        public async Task<CreateUsageRequestResultDto> Create(CreateUsageRequestDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} kind={dto.Kind}, items={dto.Items.Count}, fileName={dto.Evidence?.FileName}");
            var currentUserId = getCurrentUserId();
            var reader = _khoDbContext.Readers.Where(r => r.UserId == currentUserId && r.Status == ReaderConst.STATUS_APPROVED)
                .OrderByDescending(r => r.Id).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestReaderNotApproved);
            if (dto.Kind == UsageRequestConst.KIND_INFO)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestKindNotSupported);
            }
            if (!UsageRequestConst.KIND_NAMES.ContainsKey(dto.Kind))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestInvalid, UsageRequestConst.KIND_INVALID);
            }
            var purpose = StringUtils.TrimToNull(dto.Purpose) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestPurposeRequired);
            var researchTopic = StringUtils.TrimToNull(dto.ResearchTopic) ?? reader.ResearchTopic;
            if (!UsageRequestConst.DELIVERY_NAMES.ContainsKey(dto.DeliveryMethod))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestInvalid, UsageRequestConst.DELIVERY_INVALID);
            }
            var deliveryAddress = StringUtils.TrimToNull(dto.DeliveryAddress);
            if (dto.DeliveryMethod == UsageRequestConst.DELIVERY_POST && deliveryAddress == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDeliveryAddressRequired);
            }
            CheckTextLengths((purpose, UsageRequestConst.PURPOSE_MAX_LENGTH, UsageRequestConst.LABEL_PURPOSE),
                (researchTopic, UsageRequestConst.RESEARCH_TOPIC_MAX_LENGTH, UsageRequestConst.LABEL_RESEARCH_TOPIC),
                (deliveryAddress, UsageRequestConst.DELIVERY_ADDRESS_MAX_LENGTH, UsageRequestConst.LABEL_DELIVERY_ADDRESS));

            // Kiểm và dựng các dòng từ giỏ; phiếu sao lấy hồ sơ từ văn bản và kiểm khoảng trang với số trang khai của văn bản
            if (dto.Items.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNoItems);
            }
            List<UsageRequestItem> rows;
            if (dto.Kind == UsageRequestConst.KIND_READ)
            {
                if (dto.Items.Any(i => i.DossierId == null))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNoItems);
                }
                if (dto.Items.Select(i => i.DossierId).Distinct().Count() != dto.Items.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDuplicateItem);
                }
                rows = dto.Items.Select(i => new UsageRequestItem { DossierId = i.DossierId!.Value }).ToList();
            }
            else
            {
                if (dto.Items.Any(i => i.DocumentId == null))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNoItems);
                }
                if (dto.Items.Any(i => i.CopyFormat == null || !UsageRequestConst.COPY_FORMAT_NAMES.ContainsKey(i.CopyFormat.Value)
                    || i.AuthType == null || !UsageRequestConst.AUTH_NAMES.ContainsKey(i.AuthType.Value)))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestInvalid, UsageRequestConst.COPY_OPTION_INVALID);
                }
                if (dto.Items.Select(i => i.DocumentId).Distinct().Count() != dto.Items.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDuplicateItem);
                }
                // Trống cả hai là sao cả văn bản; nhập thì phải đủ cặp, từ ≥ 1, đến ≥ từ
                if (dto.Items.Any(i => (i.FromPage == null) != (i.ToPage == null) || i.FromPage < 1 || i.ToPage < i.FromPage))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestPageRangeInvalid);
                }
                // Gói DIP phải giữ chữ ký gốc (TT05 Đ42.1) nên cấp nguyên văn bản
                if (dto.Items.Any(i => i.AuthType == UsageRequestConst.AUTH_DIP && i.FromPage != null))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDipPageRange);
                }
                var documentIds = dto.Items.Select(i => i.DocumentId!.Value).ToList();
                var documents = _khoDbContext.ArchiveDocuments.Where(d => documentIds.Contains(d.Id)).ToDictionary(d => d.Id, d => d.DossierId);
                if (documents.Count != documentIds.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDocumentNotFound);
                }
                var pageCounts = (from v in _khoDbContext.ArchiveDocumentDatas
                                  join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                  where documentIds.Contains(v.DocumentId) && f.Code == ArchiveConst.ELEMENT_NUMBER_OF_PAGE
                                  select new { v.DocumentId, v.Value })
                                 .AsEnumerable()
                                 .GroupBy(v => v.DocumentId)
                                 .ToDictionary(g => g.Key, g => int.TryParse(g.First().Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : (int?)null);
                if (dto.Items.Any(i => i.ToPage != null && pageCounts.GetValueOrDefault(i.DocumentId!.Value) is int pages && i.ToPage > pages))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestPageRangeInvalid);
                }
                rows = dto.Items.Select(i => new UsageRequestItem
                {
                    DossierId = documents[i.DocumentId!.Value],
                    DocumentId = i.DocumentId,
                    FromPage = i.FromPage,
                    ToPage = i.ToPage,
                    CopyFormat = i.CopyFormat,
                    AuthType = i.AuthType,
                }).ToList();
            }
            var dossierIds = rows.Select(r => r.DossierId).Distinct().ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id))
                .Select(d => new { d.Id, d.FileCode, d.Mode }).ToList();
            if (dossiers.Count != dossierIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDossierNotVisible);
            }
            // Hồ sơ Mật không bao giờ công bố nên thường đã bị lọc ở bước sau; kiểm trước để báo đúng lý do.
            // Lỗi chỉ nhắc lại Id độc giả gửi lên, không trả FileCode của hồ sơ độc giả không được thấy
            var secret = dossiers.Where(d => d.Mode == ArchiveConst.MODE_SECRET).Select(d => d.Id).ToList();
            if (secret.Count > 0)
            {
                throw ListError(ErrorCodes.UsageErrorRequestDossierSecret, secret);
            }
            var visibleIds = _archiveSearchService.FindVisibleDossierIds(dossierIds);
            var hidden = dossiers.Where(d => !visibleIds.Contains(d.Id)).Select(d => d.Id).ToList();
            if (hidden.Count > 0)
            {
                throw ListError(ErrorCodes.UsageErrorRequestDossierNotVisible, hidden);
            }
            var maxDossiers = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_REQUEST_MAX_DOSSIERS) ?? 0);
            if (maxDossiers > 0 && dossierIds.Count > maxDossiers)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestTooManyDossiers,
                    String.Format(UsageRequestConst.ITEM_LIST_FORMAT, ErrorMessages.GetMessage(ErrorCodes.UsageErrorRequestTooManyDossiers), maxDossiers));
            }
            var modes = dossiers.ToDictionary(d => d.Id, d => d.Mode);
            // Hạn xét lấy dòng lâu nhất: hồ sơ sử dụng có điều kiện theo hạn riêng, còn lại theo loại phiếu đọc / sao
            var days = 0;
            foreach (var row in rows)
            {
                row.ModeSnapshot = modes[row.DossierId];
                var reviewCode = row.ModeSnapshot == PublishConst.MODE_CONDITIONAL ? BusinessRuleConst.CODE_REVIEW_CONDITIONAL
                    : dto.Kind == UsageRequestConst.KIND_COPY ? BusinessRuleConst.CODE_REVIEW_COPY
                    : BusinessRuleConst.CODE_REVIEW_PUBLIC;
                days = Math.Max(days, (int)(_businessRuleService.GetValue(reviewCode) ?? 0));
            }
            var now = GetVietnamTime();

            string? objectKey = null;
            string? evidenceFileName = null;
            if (dto.Evidence != null)
            {
                (objectKey, evidenceFileName) = await UploadEvidenceAsync(dto.Evidence);
            }
            UsageRequest request;
            try
            {
                // Transaction giữ khoá cấp số tới lúc lưu để hai độc giả gửi cùng lúc không trùng mã phiếu
                using (var transaction = _khoDbContext.Database.BeginTransaction())
                {
                    _khoDbContext.Database.ExecuteSqlRaw(UsageRequestConst.CREATE_LOCK_SQL);
                    // Phiếu không xoá nhưng vẫn đếm cả dòng xoá mềm để số không lặp lại
                    var number = _khoDbContext.UsageRequests.IgnoreQueryFilters()
                        .Count(r => r.Code.StartsWith(String.Format(UsageRequestConst.CODE_PREFIX_FORMAT, now.Year))) + 1;
                    request = new UsageRequest
                    {
                        Code = String.Format(CultureInfo.InvariantCulture, UsageRequestConst.CODE_FORMAT, now.Year, number),
                        ReaderUserId = currentUserId,
                        Kind = dto.Kind,
                        Purpose = purpose,
                        ResearchTopic = researchTopic,
                        EvidenceObjectKey = objectKey,
                        EvidenceFileName = evidenceFileName,
                        DeliveryMethod = dto.DeliveryMethod,
                        DeliveryAddress = deliveryAddress,
                        Status = UsageRequestConst.STATUS_WAITING,
                        ReceivedDate = now,
                        Deadline = _workingDayService.AddWorkingDays(now.Date, days),
                        CreatedBy = currentUserId,
                        CreatedDate = now,
                    };
                    _khoDbContext.UsageRequests.Add(request);
                    _khoDbContext.SaveChanges();
                    foreach (var row in rows)
                    {
                        row.RequestId = request.Id;
                        row.Status = UsageRequestConst.ITEM_STATUS_WAITING;
                        row.CreatedBy = currentUserId;
                        row.CreatedDate = now;
                    }
                    _khoDbContext.UsageRequestItems.AddRange(rows);
                    AddHistory(request.Id, null, request.Status, null);
                    AddAuditLog(UsageRequestConst.ACTION_CREATE, AuditLogConstants.ACTION_TYPE_CREATE,
                        String.Format(UsageRequestConst.AUDIT_CREATE_FORMAT, request.Code, rows.Count), null,
                        new { request.Code, request.Kind, request.Deadline, Items = rows.Select(r => new { r.DossierId, r.DocumentId, r.FromPage, r.ToPage, r.CopyFormat, r.AuthType }) });
                    _khoDbContext.SaveChanges();
                    transaction.Commit();
                }
            }
            catch
            {
                if (objectKey != null)
                {
                    await _fileStorageExternal.DeleteAsync(objectKey);
                }
                throw;
            }

            await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_SUBMITTED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW), true,
                request.Deadline.ToString(UsageRequestConst.DATE_FORMAT, CultureInfo.InvariantCulture));
            return new CreateUsageRequestResultDto { Id = request.Id, Code = request.Code, Deadline = request.Deadline };
        }

        // Độc giả huỷ phiếu của mình khi chưa ai xét
        public void Cancel(int id)
        {
            _logger.LogInformation($"{nameof(Cancel)} id={id}");
            var currentUserId = getCurrentUserId();
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                var request = _khoDbContext.UsageRequests.FirstOrDefault(r => r.Id == id && r.ReaderUserId == currentUserId)
                    ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
                if (request.Status != UsageRequestConst.STATUS_WAITING)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotCancelable);
                }
                ChangeStatus(request, UsageRequestConst.STATUS_CANCELLED, null);
                AddAuditLog(UsageRequestConst.ACTION_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_CANCEL_FORMAT, request.Code),
                    new { Status = UsageRequestConst.STATUS_WAITING }, new { request.Status });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
        }

        public PagingResult<GetListUsageRequestDto> FindMyPaging(FindPagingMyUsageRequestDto dto)
        {
            _logger.LogInformation($"{nameof(FindMyPaging)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var query = _khoDbContext.UsageRequests.Where(r => r.ReaderUserId == currentUserId
                && (dto.Status == null || r.Status == dto.Status)
                && (String.IsNullOrEmpty(dto.Keyword) || r.Code.Contains(dto.Keyword)));
            return ToPaging(query, dto, false);
        }

        // Danh sách của viên chức / Lãnh đạo: lọc trạng thái, loại, quá hạn, tab chờ Lãnh đạo duyệt
        public PagingResult<GetListUsageRequestDto> FindPaging(FindPagingUsageRequestDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            var today = GetVietnamTime().Date;
            var query = from r in _khoDbContext.UsageRequests
                        join u in _khoDbContext.Users on r.ReaderUserId equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        where (dto.Status == null || r.Status == dto.Status)
                            && (dto.Kind == null || r.Kind == dto.Kind)
                            && (dto.IsOverdue != true || (UsageRequestConst.OPEN_STATUSES.Contains(r.Status) && r.Deadline < today))
                            && (dto.WaitingApproval != true || _khoDbContext.UsageRequestItems.Any(i => i.RequestId == r.Id && i.BatchNo != null && i.ApprovedDate == null))
                            && (String.IsNullOrEmpty(dto.Keyword) || r.Code.Contains(dto.Keyword) || (u != null && u.FullName.Contains(dto.Keyword)))
                        select r;
            return ToPaging(query, dto, true);
        }

        // Danh sách của cơ quan QLNN: phiếu có dòng đã trình
        public PagingResult<GetListUsageRequestDto> FindStatePaging(FindPagingStateUsageRequestDto dto)
        {
            _logger.LogInformation($"{nameof(FindStatePaging)} dto={JsonSerializer.Serialize(dto)}");
            var query = _khoDbContext.UsageRequests.Where(r =>
                _khoDbContext.UsageRequestItems.Any(i => i.RequestId == r.Id && i.StateSubmittedDate != null
                    && (dto.Pending != true || i.Status == UsageRequestConst.ITEM_STATUS_AT_STATE))
                && (String.IsNullOrEmpty(dto.Keyword) || r.Code.Contains(dto.Keyword)));
            return ToPaging(query, dto, true);
        }

        // Chi tiết phiếu: viên chức / Lãnh đạo xem mọi phiếu; QLNN xem phiếu có dòng trình; độc giả chỉ phiếu của mình và chỉ thấy kết quả đã duyệt
        public FindUsageRequestByIdDto FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)} id={id}");
            var request = GetVisibleRequest(id, out var isReaderView);
            var item = (from r in _khoDbContext.UsageRequests
                        join u in _khoDbContext.Users on r.ReaderUserId equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        join pu in _khoDbContext.Users on r.PaidConfirmedBy equals pu.Id into payers
                        from pu in payers.DefaultIfEmpty()
                        join au in _khoDbContext.Users on r.ResultApprovedBy equals au.Id into approvers
                        from au in approvers.DefaultIfEmpty()
                        where r.Id == id
                        select new FindUsageRequestByIdDto
                        {
                            Id = r.Id,
                            Code = r.Code,
                            Kind = r.Kind,
                            ReaderName = u != null ? u.FullName : null,
                            ReaderEmail = u != null ? u.Email : null,
                            ReaderUserId = r.ReaderUserId,
                            Status = r.Status,
                            ReceivedDate = r.ReceivedDate,
                            Deadline = r.Deadline,
                            Purpose = r.Purpose,
                            ResearchTopic = r.ResearchTopic,
                            DeliveryMethod = r.DeliveryMethod,
                            DeliveryAddress = r.DeliveryAddress,
                            EvidenceFileName = r.EvidenceFileName,
                            ReadUntil = r.ReadUntil,
                            PaidConfirmedByName = pu != null ? pu.FullName : null,
                            PaidConfirmedDate = r.PaidConfirmedDate,
                            InfoForm = r.InfoForm,
                            InfoTopic = r.InfoTopic,
                            InfoDescription = r.InfoDescription,
                            ResultFileName = r.ResultFileName,
                            ResultNote = r.ResultNote,
                            ResultApprovedByName = au != null ? au.FullName : null,
                            ResultApprovedDate = r.ResultApprovedDate,
                            ResultSigningBatchId = r.ResultSigningBatchId,
                            IsResultSigned = r.ResultSignedObjectKey != null,
                        }).First();
            item.DeliveryMethodName = UsageRequestConst.DELIVERY_NAMES.GetValueOrDefault(item.DeliveryMethod, String.Empty);
            if (request.Kind == UsageRequestConst.KIND_INFO)
            {
                item.InfoFormName = UsageRequestConst.INFO_FORM_NAMES.GetValueOrDefault(request.InfoForm ?? 0);
                item.RequiresSigning = UsageRequestConst.INFO_SIGNED_FORMS.Contains(request.InfoForm ?? 0);
                item.CatalogFields = (request.CatalogFields == null ? [] : JsonSerializer.Deserialize<List<string>>(request.CatalogFields)!)
                    .Select(c => new UsageInfoCatalogFieldDto { Code = c, Name = UsageRequestConst.CATALOG_FIELD_NAMES.GetValueOrDefault(c, c) })
                    .ToList();
                item.ResultExtras = request.ResultExtraObjectKeys == null ? [] : JsonSerializer.Deserialize<List<UsageInfoExtraFileDto>>(request.ResultExtraObjectKeys)!;
            }
            var items = (from i in _khoDbContext.UsageRequestItems
                         join d in _khoDbContext.ArchiveDossiers.IgnoreQueryFilters() on i.DossierId equals d.Id
                         join doc in _khoDbContext.ArchiveDocuments.IgnoreQueryFilters() on i.DocumentId equals doc.Id into docs
                         from doc in docs.DefaultIfEmpty()
                         join ru in _khoDbContext.Users on i.ReviewedBy equals ru.Id into reviewers
                         from ru in reviewers.DefaultIfEmpty()
                         join su in _khoDbContext.Users on i.StateBy equals su.Id into states
                         from su in states.DefaultIfEmpty()
                         where i.RequestId == id
                         orderby d.FileCode, doc.OrderNo, i.Id
                         select new UsageRequestItemDto
                         {
                             Id = i.Id,
                             DossierId = i.DossierId,
                             FileCode = d.FileCode,
                             DossierTitle = d.Title,
                             DocumentId = i.DocumentId,
                             DocId = doc != null ? doc.DocId : null,
                             FromPage = i.FromPage,
                             ToPage = i.ToPage,
                             CopyFormat = i.CopyFormat,
                             AuthType = i.AuthType,
                             IsConditional = i.ModeSnapshot == PublishConst.MODE_CONDITIONAL,
                             Status = i.Status,
                             ReviewOpinion = i.ReviewOpinion,
                             RejectReason = i.RejectReason,
                             ReviewedByName = ru != null ? ru.FullName : null,
                             ReviewedDate = i.ReviewedDate,
                             StateSubmittedDate = i.StateSubmittedDate,
                             StateOpinion = i.StateOpinion,
                             StateByName = su != null ? su.FullName : null,
                             StateDate = i.StateDate,
                             BatchNo = i.BatchNo,
                             ApprovedDate = i.ApprovedDate,
                         }).ToList();
            foreach (var requestItem in items)
            {
                requestItem.StatusName = UsageRequestConst.ITEM_STATUS_NAMES.GetValueOrDefault(requestItem.Status, String.Empty);
                requestItem.CopyFormatName = requestItem.CopyFormat == null ? null : UsageRequestConst.COPY_FORMAT_NAMES.GetValueOrDefault(requestItem.CopyFormat.Value);
                requestItem.AuthTypeName = requestItem.AuthType == null ? null : UsageRequestConst.AUTH_NAMES.GetValueOrDefault(requestItem.AuthType.Value);
                requestItem.IsGranted = requestItem.ApprovedDate == null ? null : UsageRequestConst.ITEM_GRANTED_STATUSES.Contains(requestItem.Status);
            }
            item.Items = items;
            item.ItemCount = item.Items.Count;
            item.AtStateCount = item.Items.Count(i => i.Status == UsageRequestConst.ITEM_STATUS_AT_STATE);
            item.PendingBatchNo = item.Items.Where(i => i.BatchNo != null && i.ApprovedDate == null).Select(i => i.BatchNo).FirstOrDefault();
            FillNames(item, GetVietnamTime().Date);
            var histories = (from h in _khoDbContext.SubmissionStatusHistories
                             join u in _khoDbContext.Users on h.CreatedBy equals u.Id into users
                             from u in users.DefaultIfEmpty()
                             where h.RefType == UsageRequestConst.REF_TYPE_USAGE_REQUEST && h.RefId == id
                             orderby h.CreatedDate, h.Id
                             select new UsageRequestHistoryDto
                             {
                                 FromStatus = h.FromStatus,
                                 ToStatus = h.ToStatus,
                                 Note = h.Note,
                                 CreatedByName = u != null ? u.FullName : null,
                                 CreatedDate = h.CreatedDate,
                             }).ToList();
            foreach (var history in histories)
            {
                history.FromStatusName = history.FromStatus == null ? null : UsageRequestConst.STATUS_NAMES.GetValueOrDefault(history.FromStatus.Value);
                history.ToStatusName = UsageRequestConst.STATUS_NAMES.GetValueOrDefault(history.ToStatus, String.Empty);
            }
            item.Histories = histories;
            if (isReaderView)
            {
                // Độc giả chỉ thấy kết quả đã được Lãnh đạo duyệt; ý kiến nội bộ, người xét, đợt không hiện
                foreach (var requestItem in item.Items)
                {
                    if (requestItem.ApprovedDate == null)
                    {
                        requestItem.Status = UsageRequestConst.ITEM_STATUS_WAITING;
                        requestItem.StatusName = UsageRequestConst.ITEM_STATUS_NAMES[UsageRequestConst.ITEM_STATUS_WAITING];
                        requestItem.RejectReason = null;
                    }
                    else if (requestItem.IsGranted == true)
                    {
                        requestItem.RejectReason = null;
                    }
                    requestItem.ReviewOpinion = null;
                    requestItem.ReviewedByName = null;
                    requestItem.ReviewedDate = null;
                    requestItem.StateSubmittedDate = null;
                    requestItem.StateOpinion = null;
                    requestItem.StateByName = null;
                    requestItem.StateDate = null;
                    requestItem.BatchNo = null;
                }
                item.AtStateCount = 0;
                item.PendingBatchNo = null;
                item.PaidConfirmedByName = null;
                // Kết quả cung cấp thông tin chỉ hiện khi đã trả; tệp kèm là tệp làm việc nội bộ
                item.ResultExtras = [];
                item.ResultSigningBatchId = null;
                item.ResultApprovedByName = null;
                if (item.Status != UsageRequestConst.STATUS_DONE)
                {
                    item.ResultFileName = null;
                    item.ResultNote = null;
                    item.ResultApprovedDate = null;
                    item.IsResultSigned = false;
                }
                // Chỉ giữ các lần đổi trạng thái phiếu; sự kiện nội bộ (trình QLNN, trình / trả lại đợt) không hiện.
                // Lý do từ chối phiếu cung cấp thông tin phải báo độc giả (TT05 Đ46) nên giữ ghi chú của lần sang Từ chối
                item.Histories = item.Histories.Where(h => h.FromStatus != h.ToStatus).ToList();
                foreach (var history in item.Histories)
                {
                    history.CreatedByName = null;
                    if (!(item.Kind == UsageRequestConst.KIND_INFO && history.ToStatus == UsageRequestConst.STATUS_REJECTED))
                    {
                        history.Note = null;
                    }
                }
            }
            return item;
        }

        public string FindEvidenceUrl(int id)
        {
            _logger.LogInformation($"{nameof(FindEvidenceUrl)} id={id}");
            var request = GetVisibleRequest(id, out _);
            if (request.EvidenceObjectKey == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestEvidenceNotFound);
            }
            return _fileStorageExternal.GetTemporaryUrl(request.EvidenceObjectKey, request.EvidenceFileName ?? Path.GetFileName(request.EvidenceObjectKey),
                TimeSpan.FromMinutes(UsageRequestConst.EVIDENCE_URL_MINUTES));
        }

        // Viên chức cho ý kiến từng dòng; dòng có điều kiện "Đồng ý" chỉ ghi ý kiến, còn chờ trình QLNN. Ý kiến đầu tiên chuyển phiếu sang Đang xét
        public async Task ReviewItems(int id, ReviewUsageRequestItemsDto dto)
        {
            _logger.LogInformation($"{nameof(ReviewItems)} id={id}, items={dto.Items.Count}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            var statusChanged = false;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetOpenRequest(id);
                var ids = dto.Items.Select(i => i.ItemId).ToList();
                if (ids.Count == 0 || ids.Distinct().Count() != ids.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestInvalid);
                }
                var items = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == id && ids.Contains(i.Id)).ToDictionary(i => i.Id);
                if (items.Count != ids.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestInvalid);
                }
                var now = GetVietnamTime();
                foreach (var input in dto.Items)
                {
                    var item = items[input.ItemId];
                    if (item.ApprovedDate != null || item.BatchNo != null
                        || item.Status is not (UsageRequestConst.ITEM_STATUS_WAITING or UsageRequestConst.ITEM_STATUS_AGREED or UsageRequestConst.ITEM_STATUS_REJECTED))
                    {
                        throw new UserFriendlyException(ErrorCodes.UsageErrorRequestItemNotReviewable);
                    }
                    var opinion = StringUtils.TrimToNull(input.Opinion);
                    var reason = StringUtils.TrimToNull(input.RejectReason);
                    CheckTextLengths((opinion, UsageRequestConst.OPINION_MAX_LENGTH, UsageRequestConst.LABEL_OPINION),
                        (reason, UsageRequestConst.OPINION_MAX_LENGTH, UsageRequestConst.LABEL_REASON));
                    if (input.Agree)
                    {
                        item.Status = IsConditional(item) ? UsageRequestConst.ITEM_STATUS_WAITING : UsageRequestConst.ITEM_STATUS_AGREED;
                        item.RejectReason = null;
                    }
                    else
                    {
                        item.Status = UsageRequestConst.ITEM_STATUS_REJECTED;
                        item.RejectReason = reason ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestRejectReasonRequired);
                    }
                    item.ReviewOpinion = opinion;
                    item.ReviewedBy = currentUserId;
                    item.ReviewedDate = now;
                    item.ModifiedBy = currentUserId;
                    item.ModifiedDate = now;
                }
                if (request.Status == UsageRequestConst.STATUS_WAITING)
                {
                    ChangeStatus(request, UsageRequestConst.STATUS_REVIEWING, null);
                    statusChanged = true;
                }
                AddAuditLog(UsageRequestConst.ACTION_REVIEW, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_REVIEW_FORMAT, request.Code, dto.Items.Count),
                    null, dto.Items.Select(i => new { i.ItemId, i.Agree, Status = items[i.ItemId].Status }));
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            if (statusChanged)
            {
                await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_STATUS, [request.ReaderUserId], false, UsageRequestConst.STATUS_NAMES[request.Status]);
            }
        }

        // Trình QLNN các dòng có điều kiện đã có ý kiến đồng ý của viên chức (TT05 Đ36.1d)
        public async Task SubmitToState(int id)
        {
            _logger.LogInformation($"{nameof(SubmitToState)} id={id}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            int count;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetOpenRequest(id);
                var items = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == id && i.ModeSnapshot == PublishConst.MODE_CONDITIONAL
                    && i.Status == UsageRequestConst.ITEM_STATUS_WAITING && i.ReviewedDate != null && i.ApprovedDate == null).ToList();
                if (items.Count == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNothingForState);
                }
                var now = GetVietnamTime();
                foreach (var item in items)
                {
                    item.Status = UsageRequestConst.ITEM_STATUS_AT_STATE;
                    item.StateSubmittedDate = now;
                    item.ModifiedBy = currentUserId;
                    item.ModifiedDate = now;
                }
                count = items.Count;
                AddHistory(request.Id, request.Status, request.Status, String.Format(UsageRequestConst.HISTORY_SUBMIT_STATE_FORMAT, count));
                AddAuditLog(UsageRequestConst.ACTION_REVIEW, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_SUBMIT_STATE_FORMAT, request.Code, count),
                    null, items.Select(i => i.Id));
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_STATE_SUBMITTED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE),
                false, String.Format(UsageRequestConst.HISTORY_SUBMIT_STATE_FORMAT, count));
        }

        // QLNN cho ý kiến từng dòng đang trình, hoặc một ý kiến chung áp mọi dòng đang trình của phiếu (TT05 Đ36.2b); không đồng ý bắt ý kiến
        public async Task StateReview(int id, StateReviewUsageRequestDto dto)
        {
            _logger.LogInformation($"{nameof(StateReview)} id={id}, items={dto.Items.Count}, generalAgree={dto.GeneralAgree}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            int count;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetOpenRequest(id, true);
                var atState = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == id && i.Status == UsageRequestConst.ITEM_STATUS_AT_STATE).ToDictionary(i => i.Id);
                List<(UsageRequestItem Item, bool Agree, string? Opinion)> decisions;
                if (dto.GeneralAgree != null)
                {
                    var opinion = StringUtils.TrimToNull(dto.GeneralOpinion);
                    decisions = atState.Values.Select(i => (i, dto.GeneralAgree.Value, opinion)).ToList();
                }
                else
                {
                    if (dto.Items.Any(i => !atState.ContainsKey(i.ItemId)) || dto.Items.Select(i => i.ItemId).Distinct().Count() != dto.Items.Count)
                    {
                        throw new UserFriendlyException(ErrorCodes.UsageErrorRequestItemNotAtState);
                    }
                    decisions = dto.Items.Select(i => (atState[i.ItemId], i.Agree, StringUtils.TrimToNull(i.Opinion))).ToList();
                }
                if (decisions.Count == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestItemNotAtState);
                }
                var now = GetVietnamTime();
                foreach (var (item, agree, opinion) in decisions)
                {
                    CheckTextLengths((opinion, UsageRequestConst.OPINION_MAX_LENGTH, UsageRequestConst.LABEL_OPINION));
                    if (!agree && opinion == null)
                    {
                        throw new UserFriendlyException(ErrorCodes.UsageErrorRequestStateOpinionRequired);
                    }
                    item.Status = agree ? UsageRequestConst.ITEM_STATUS_STATE_AGREED : UsageRequestConst.ITEM_STATUS_STATE_REJECTED;
                    item.StateOpinion = opinion;
                    // Ý kiến không đồng ý của QLNN là lý do trả cho độc giả
                    item.RejectReason = agree ? null : opinion;
                    item.StateBy = currentUserId;
                    item.StateDate = now;
                    item.ModifiedBy = currentUserId;
                    item.ModifiedDate = now;
                }
                count = decisions.Count;
                AddHistory(request.Id, request.Status, request.Status, String.Format(UsageRequestConst.HISTORY_STATE_REVIEW_FORMAT, count));
                AddAuditLog(UsageRequestConst.ACTION_STATE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_STATE_REVIEW_FORMAT, request.Code, count),
                    null, decisions.Select(d => new { d.Item.Id, d.Agree, d.Opinion }));
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_STATE_REVIEWED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW),
                true, String.Format(UsageRequestConst.HISTORY_STATE_REVIEW_FORMAT, count));
        }

        // Trình Lãnh đạo một đợt gồm các dòng đã có ý kiến cuối; dòng đang chờ QLNN đi đợt sau (TT05 Đ36.1e, TT06 Đ21.2b)
        public async Task SubmitBatch(int id)
        {
            _logger.LogInformation($"{nameof(SubmitBatch)} id={id}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            int batchNo;
            int count;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetOpenRequest(id);
                var items = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == id).ToList();
                if (items.Any(i => i.BatchNo != null && i.ApprovedDate == null))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestBatchPending);
                }
                var eligible = items.Where(i => i.ApprovedDate == null && UsageRequestConst.ITEM_DECIDED_STATUSES.Contains(i.Status)).ToList();
                if (eligible.Count == 0 || items.Any(i => i.ApprovedDate == null && i.Status == UsageRequestConst.ITEM_STATUS_WAITING))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestBatchNotReady);
                }
                batchNo = items.Max(i => i.BatchNo ?? 0) + 1;
                var now = GetVietnamTime();
                foreach (var item in eligible)
                {
                    item.BatchNo = batchNo;
                    item.ModifiedBy = currentUserId;
                    item.ModifiedDate = now;
                }
                count = eligible.Count;
                AddHistory(request.Id, request.Status, request.Status, String.Format(UsageRequestConst.HISTORY_SUBMIT_BATCH_FORMAT, batchNo, count));
                AddAuditLog(UsageRequestConst.ACTION_REVIEW, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_SUBMIT_BATCH_FORMAT, request.Code, batchNo),
                    null, eligible.Select(i => i.Id));
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_BATCH_SUBMITTED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE),
                true, String.Format(UsageRequestConst.HISTORY_SUBMIT_BATCH_FORMAT, batchNo, count));
        }

        // Lãnh đạo duyệt đợt, có thể đổi dòng được đồng ý sang không duyệt kèm lý do; trả kết quả đợt cho độc giả.
        // Phiếu đọc có dòng được duyệt thì hạn đọc tính lại từ ngày duyệt đợt này; mọi dòng có kết quả thì đóng phiếu
        public async Task ApproveBatch(int id, ApproveUsageRequestBatchDto dto)
        {
            _logger.LogInformation($"{nameof(ApproveBatch)} id={id}, rejectItems={dto.RejectItems.Count}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            string note;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetOpenRequest(id);
                var items = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == id).ToList();
                var batch = items.Where(i => i.BatchNo != null && i.ApprovedDate == null).ToList();
                if (batch.Count == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNoPendingBatch);
                }
                var batchById = batch.ToDictionary(i => i.Id);
                if (dto.RejectItems.Any(r => !batchById.ContainsKey(r.ItemId)) || dto.RejectItems.Select(r => r.ItemId).Distinct().Count() != dto.RejectItems.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestItemNotInBatch);
                }
                var now = GetVietnamTime();
                foreach (var reject in dto.RejectItems)
                {
                    var reason = StringUtils.TrimToNull(reject.Reason) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestRejectReasonRequired);
                    CheckTextLengths((reason, UsageRequestConst.OPINION_MAX_LENGTH, UsageRequestConst.LABEL_REASON));
                    var item = batchById[reject.ItemId];
                    item.Status = UsageRequestConst.ITEM_STATUS_REJECTED;
                    item.RejectReason = reason;
                }
                foreach (var item in batch)
                {
                    item.ApprovedBy = currentUserId;
                    item.ApprovedDate = now;
                    item.ModifiedBy = currentUserId;
                    item.ModifiedDate = now;
                }
                var batchNo = batch[0].BatchNo!.Value;
                var granted = batch.Count(i => UsageRequestConst.ITEM_GRANTED_STATUSES.Contains(i.Status));
                if (request.Kind == UsageRequestConst.KIND_READ && granted > 0)
                {
                    request.ReadUntil = now.Date.AddDays((int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_READING_COPY_DURATION) ?? 0));
                    _usageCopyService.SyncReadingCopies(request, batch.Where(i => UsageRequestConst.ITEM_GRANTED_STATUSES.Contains(i.Status)).ToList(), currentUserId, now);
                }
                note = String.Format(UsageRequestConst.HISTORY_APPROVE_BATCH_FORMAT, batchNo, granted, batch.Count - granted);
                if (items.All(i => i.ApprovedDate != null))
                {
                    var anyGranted = items.Any(i => UsageRequestConst.ITEM_GRANTED_STATUSES.Contains(i.Status));
                    ChangeStatus(request, anyGranted ? UsageRequestConst.STATUS_DONE : UsageRequestConst.STATUS_REJECTED, note);
                }
                else
                {
                    AddHistory(request.Id, request.Status, request.Status, note);
                    request.ModifiedBy = currentUserId;
                    request.ModifiedDate = now;
                }
                AddAuditLog(UsageRequestConst.ACTION_APPROVE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_APPROVE_BATCH_FORMAT, request.Code, batchNo),
                    null, new { request.Status, request.ReadUntil, Items = batch.Select(i => new { i.Id, i.Status, i.RejectReason }) });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            var statusName = UsageRequestConst.STATUS_NAMES[request.Status];
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_RESULT, [request.ReaderUserId], false,
                String.Join(UsageRequestConst.ERROR_SEPARATOR, note, statusName));
        }

        // Lãnh đạo trả lại đợt cho viên chức: các dòng giữ ý kiến, ra khỏi đợt để viên chức sửa rồi trình lại
        public async Task ReturnBatch(int id, ReturnUsageRequestBatchDto dto)
        {
            _logger.LogInformation($"{nameof(ReturnBatch)} id={id}");
            var currentUserId = getCurrentUserId();
            var reason = StringUtils.TrimToNull(dto.Reason) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestReturnReasonRequired);
            CheckTextLengths((reason, UsageRequestConst.OPINION_MAX_LENGTH, UsageRequestConst.LABEL_REASON));
            UsageRequest request;
            string note;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetOpenRequest(id);
                var batch = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == id && i.BatchNo != null && i.ApprovedDate == null).ToList();
                if (batch.Count == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNoPendingBatch);
                }
                var batchNo = batch[0].BatchNo!.Value;
                var now = GetVietnamTime();
                foreach (var item in batch)
                {
                    item.BatchNo = null;
                    item.ModifiedBy = currentUserId;
                    item.ModifiedDate = now;
                }
                note = String.Format(UsageRequestConst.HISTORY_RETURN_BATCH_FORMAT, batchNo, reason);
                AddHistory(request.Id, request.Status, request.Status, note);
                AddAuditLog(UsageRequestConst.ACTION_APPROVE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_RETURN_BATCH_FORMAT, request.Code, batchNo),
                    null, new { Reason = reason, Items = batch.Select(i => i.Id) });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_BATCH_RETURNED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW),
                true, note);
        }

        // Không tính phí (L2-7): viên chức tuỳ chọn ghi đã thu trên phiếu có dòng được duyệt, không chặn bước nào
        public void ConfirmPaid(int id)
        {
            _logger.LogInformation($"{nameof(ConfirmPaid)} id={id}");
            var currentUserId = getCurrentUserId();
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                var request = _khoDbContext.UsageRequests.FirstOrDefault(r => r.Id == id) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
                if (request.PaidConfirmedDate != null)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestPaidConfirmed);
                }
                if (!_khoDbContext.UsageRequestItems.Any(i => i.RequestId == id && i.ApprovedDate != null && UsageRequestConst.ITEM_GRANTED_STATUSES.Contains(i.Status)))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorRequestPaidNotAllowed);
                }
                var now = GetVietnamTime();
                request.PaidConfirmedBy = currentUserId;
                request.PaidConfirmedDate = now;
                request.ModifiedBy = currentUserId;
                request.ModifiedDate = now;
                AddHistory(request.Id, request.Status, request.Status, UsageRequestConst.HISTORY_PAID);
                AddAuditLog(UsageRequestConst.ACTION_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_PAID_FORMAT, request.Code),
                    null, new { request.PaidConfirmedBy, request.PaidConfirmedDate });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
        }

        private static bool IsConditional(UsageRequestItem item)
        {
            return item.ModeSnapshot == PublishConst.MODE_CONDITIONAL;
        }

        private async Task<(string ObjectKey, string FileName)> UploadEvidenceAsync(Microsoft.AspNetCore.Http.IFormFile file)
        {
            var fileName = Path.GetFileName(file.FileName);
            var extension = Path.GetExtension(fileName);
            if (file.Length == 0 || file.Length > ReaderConst.ATTACHMENT_MAX_BYTES
                || !ReaderConst.ATTACHMENT_MIME_TYPES.TryGetValue(extension, out var contentType)
                || !await FileUtils.HasSignatureAsync(file.OpenReadStream(), EvidenceSignatures[extension]))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestEvidenceInvalid);
            }
            CheckTextLengths((fileName, UsageRequestConst.FILE_NAME_MAX_LENGTH, UsageRequestConst.LABEL_EVIDENCE));
            var objectKey = String.Format(UsageRequestConst.EVIDENCE_OBJECT_KEY_FORMAT, Guid.NewGuid().ToString("N"), extension.ToLowerInvariant());
            await using (var content = file.OpenReadStream())
            {
                await _fileStorageExternal.UploadPrivateAsync(content, objectKey, contentType);
            }
            return (objectKey, fileName);
        }

        private void LockRequest(int id)
        {
            _khoDbContext.Database.ExecuteSqlRaw(UsageRequestConst.REQUEST_LOCK_SQL, String.Format(CultureInfo.InvariantCulture, UsageRequestConst.REQUEST_LOCK_RESOURCE_FORMAT, id));
        }

        // Phiếu cung cấp thông tin chỉ dùng chung bước QLNN cho ý kiến; các bước xét / trình / duyệt đợt của phiếu đọc / sao không áp cho nó
        private UsageRequest GetOpenRequest(int id, bool allowInfo = false)
        {
            var request = _khoDbContext.UsageRequests.FirstOrDefault(r => r.Id == id) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
            if (request.Kind == UsageRequestConst.KIND_INFO && !allowInfo)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestKindNotSupported);
            }
            if (!UsageRequestConst.OPEN_STATUSES.Contains(request.Status))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestClosed);
            }
            return request;
        }

        // Phiếu người đang đăng nhập được xem; không được xem thì báo không tìm thấy để không lộ phiếu của người khác
        private UsageRequest GetVisibleRequest(int id, out bool isReaderView)
        {
            var currentUserId = getCurrentUserId();
            var request = _khoDbContext.UsageRequests.FirstOrDefault(r => r.Id == id) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
            isReaderView = false;
            if (_permissionService.HasAnyPermission(currentUserId, StaffPermissions))
            {
                return request;
            }
            if (_permissionService.HasAnyPermission(currentUserId, StatePermissions)
                && _khoDbContext.UsageRequestItems.Any(i => i.RequestId == id && i.StateSubmittedDate != null))
            {
                return request;
            }
            if (request.ReaderUserId == currentUserId)
            {
                isReaderView = true;
                return request;
            }
            throw new UserFriendlyException(ErrorCodes.UsageErrorRequestNotFound);
        }

        private PagingResult<GetListUsageRequestDto> ToPaging(IQueryable<UsageRequest> requests, BaseRequestPagingDto paging, bool withReaderName)
        {
            var query = from r in requests
                        join u in _khoDbContext.Users on r.ReaderUserId equals u.Id into users
                        from u in users.DefaultIfEmpty()
                        orderby r.ReceivedDate descending, r.Id descending
                        select new GetListUsageRequestDto
                        {
                            Id = r.Id,
                            Code = r.Code,
                            Kind = r.Kind,
                            ReaderName = withReaderName && u != null ? u.FullName : null,
                            Status = r.Status,
                            ReceivedDate = r.ReceivedDate,
                            Deadline = r.Deadline,
                            ItemCount = _khoDbContext.UsageRequestItems.Count(i => i.RequestId == r.Id),
                            AtStateCount = _khoDbContext.UsageRequestItems.Count(i => i.RequestId == r.Id && i.Status == UsageRequestConst.ITEM_STATUS_AT_STATE),
                            PendingBatchNo = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == r.Id && i.BatchNo != null && i.ApprovedDate == null)
                                .Select(i => i.BatchNo).FirstOrDefault(),
                        };
            var items = query.Paging(paging).ToList();
            var total = query.Count();
            var today = GetVietnamTime().Date;
            foreach (var item in items)
            {
                FillNames(item, today);
            }
            return new PagingResult<GetListUsageRequestDto> { Items = items, TotalItems = total };
        }

        private static void FillNames(GetListUsageRequestDto item, DateTime today)
        {
            item.KindName = UsageRequestConst.KIND_NAMES.GetValueOrDefault(item.Kind, String.Empty);
            item.StatusName = UsageRequestConst.STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
            item.IsOverdue = UsageRequestConst.OPEN_STATUSES.Contains(item.Status) && item.Deadline.Date < today;
        }

        private void ChangeStatus(UsageRequest request, int toStatus, string? note)
        {
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            AddHistory(request.Id, request.Status, toStatus, note);
            request.Status = toStatus;
            request.ModifiedBy = currentUserId;
            request.ModifiedDate = now;
        }

        private void AddHistory(int requestId, int? fromStatus, int toStatus, string? note)
        {
            _khoDbContext.SubmissionStatusHistories.Add(new SubmissionStatusHistory
            {
                RefType = UsageRequestConst.REF_TYPE_USAGE_REQUEST,
                RefId = requestId,
                FromStatus = fromStatus,
                ToStatus = toStatus,
                Note = note,
                CreatedBy = getCurrentUserId(),
                CreatedDate = GetVietnamTime(),
            });
        }

        private async Task NotifyAsync(UsageRequest request, string type, List<string> userIds, bool includeAdmins, string? message)
        {
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = type,
                RefType = UsageRequestConst.REF_TYPE_USAGE_REQUEST,
                RefId = request.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = userIds,
                IncludeAdmins = includeAdmins,
                ActorUserId = getCurrentUserId(),
                ExcludeActor = true,
                SubjectName = request.Code,
                ErrorMessage = message,
            });
        }

        private static UserFriendlyException ListError(int errorCode, List<int> dossierIds)
        {
            var shown = String.Join(UsageRequestConst.ERROR_SEPARATOR, dossierIds.Order().Take(UsageRequestConst.ERROR_LIST_LIMIT));
            return new UserFriendlyException(errorCode, String.Format(UsageRequestConst.ITEM_LIST_FORMAT, ErrorMessages.GetMessage(errorCode), shown));
        }

        private static void CheckTextLengths(params (string? Value, int Max, string Label)[] fields)
        {
            var errors = fields.Where(f => f.Value != null && f.Value.Length > f.Max)
                .Select(f => String.Format(UsageRequestConst.TEXT_TOO_LONG_FORMAT, f.Label, f.Max))
                .ToList();
            if (errors.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestInvalid, String.Join(UsageRequestConst.ERROR_SEPARATOR, errors));
            }
        }
    }
}
