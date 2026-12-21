using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Interfaces;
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
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Implements
{
    // Phiếu cung cấp thông tin (TT05 Đ44–47): độc giả lập, viên chức xét (hồ sơ có điều kiện trình QLNN như phiếu đọc), viên chức kết xuất ngoài
    // hệ thống rồi tải kết quả, Lãnh đạo phê duyệt; trích xuất / tổng hợp ký số rồi mới trả. Dùng chung bảng, lịch sử, khoá với phiếu đọc / sao
    public class UsageInfoService : BaseService, IUsageInfoService
    {
        private static readonly byte[] PdfSignature = Encoding.ASCII.GetBytes("%PDF-");
        // XLSX / DOCX là gói ZIP
        private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

        private readonly IPermissionService _permissionService;
        private readonly IBusinessRuleService _businessRuleService;
        private readonly IWorkingDayService _workingDayService;
        private readonly INotificationService _notificationService;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IArchiveSearchService _archiveSearchService;
        private readonly ISystemSigningService _systemSigningService;
        private readonly IUsageCopyService _usageCopyService;

        public UsageInfoService(KhoDbContext khoDbContext, IMapper mapper, ILogger<UsageInfoService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService, IBusinessRuleService businessRuleService, IWorkingDayService workingDayService, INotificationService notificationService,
            IFileStorageExternal fileStorageExternal, IArchiveSearchService archiveSearchService, ISystemSigningService systemSigningService, IUsageCopyService usageCopyService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _businessRuleService = businessRuleService;
            _workingDayService = workingDayService;
            _notificationService = notificationService;
            _fileStorageExternal = fileStorageExternal;
            _archiveSearchService = archiveSearchService;
            _systemSigningService = systemSigningService;
            _usageCopyService = usageCopyService;
        }

        // Trường tin độc giả chọn cho danh mục và số trường tối đa (TT05 Đ44.1b)
        public UsageInfoCatalogOptionsDto FindCatalogFieldOptions()
        {
            _logger.LogInformation(nameof(FindCatalogFieldOptions));
            return new UsageInfoCatalogOptionsDto
            {
                MaxFields = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_INFO_CATALOG_MAX_FIELDS) ?? 0),
                Fields = UsageRequestConst.CATALOG_FIELD_NAMES.Select(f => new UsageInfoCatalogFieldDto { Code = f.Key, Name = f.Value }).ToList(),
            };
        }

        // Độc giả gửi phiếu Chờ xét; hạn xét = ngày nhận + REQUEST_RECEIVE_REVIEW ngày làm việc (TT05 Đ46.5)
        public async Task<CreateUsageRequestResultDto> Create(CreateUsageInfoRequestDto dto)
        {
            _logger.LogInformation($"{nameof(Create)} dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            if (!_khoDbContext.Readers.Any(r => r.UserId == currentUserId && r.Status == ReaderConst.STATUS_APPROVED))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestReaderNotApproved);
            }
            if (!UsageRequestConst.INFO_FORM_NAMES.ContainsKey(dto.InfoForm))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorInfoFormInvalid);
            }
            var topic = StringUtils.TrimToNull(dto.Topic) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorInfoTopicRequired);
            var description = StringUtils.TrimToNull(dto.Description);
            var purpose = StringUtils.TrimToNull(dto.Purpose) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestPurposeRequired);
            if (!UsageRequestConst.DELIVERY_NAMES.ContainsKey(dto.DeliveryMethod))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestInvalid, UsageRequestConst.DELIVERY_INVALID);
            }
            var deliveryAddress = StringUtils.TrimToNull(dto.DeliveryAddress);
            if (dto.DeliveryMethod == UsageRequestConst.DELIVERY_POST && deliveryAddress == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDeliveryAddressRequired);
            }
            CheckTextLengths((topic, UsageRequestConst.INFO_TOPIC_MAX_LENGTH, UsageRequestConst.LABEL_INFO_TOPIC),
                (description, UsageRequestConst.INFO_DESCRIPTION_MAX_LENGTH, UsageRequestConst.LABEL_INFO_DESCRIPTION),
                (purpose, UsageRequestConst.PURPOSE_MAX_LENGTH, UsageRequestConst.LABEL_PURPOSE),
                (deliveryAddress, UsageRequestConst.DELIVERY_ADDRESS_MAX_LENGTH, UsageRequestConst.LABEL_DELIVERY_ADDRESS));

            // Danh mục chọn 1 tới INFO_CATALOG_MAX_FIELDS trường tin; hình thức khác bỏ qua trường tin
            string? catalogFields = null;
            if (dto.InfoForm == UsageRequestConst.INFO_FORM_CATALOG)
            {
                var codes = dto.CatalogFields.Distinct().ToList();
                var maxFields = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_INFO_CATALOG_MAX_FIELDS) ?? 0);
                if (codes.Count == 0 || codes.Count > maxFields || codes.Any(c => !UsageRequestConst.CATALOG_FIELD_NAMES.ContainsKey(c)))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoCatalogFieldsInvalid);
                }
                catalogFields = JsonSerializer.Serialize(codes);
            }

            // Hồ sơ liên quan kiểm như phiếu đọc: Mật, ngoài phạm vi tra cứu của độc giả, quá số hồ sơ một phiếu
            var dossierIds = dto.DossierIds.Distinct().ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => dossierIds.Contains(d.Id)).Select(d => new { d.Id, d.Mode }).ToList();
            if (dossiers.Count != dossierIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestDossierNotVisible);
            }
            var secret = dossiers.Where(d => d.Mode == ArchiveConst.MODE_SECRET).Select(d => d.Id).ToList();
            if (secret.Count > 0)
            {
                throw ListError(ErrorCodes.UsageErrorRequestDossierSecret, secret);
            }
            if (dossierIds.Count > 0)
            {
                var visibleIds = _archiveSearchService.FindVisibleDossierIds(dossierIds);
                var hidden = dossierIds.Where(id => !visibleIds.Contains(id)).ToList();
                if (hidden.Count > 0)
                {
                    throw ListError(ErrorCodes.UsageErrorRequestDossierNotVisible, hidden);
                }
            }
            var maxDossiers = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_REQUEST_MAX_DOSSIERS) ?? 0);
            if (maxDossiers > 0 && dossierIds.Count > maxDossiers)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestTooManyDossiers,
                    String.Format(UsageRequestConst.ITEM_LIST_FORMAT, ErrorMessages.GetMessage(ErrorCodes.UsageErrorRequestTooManyDossiers), maxDossiers));
            }

            var now = GetVietnamTime();
            var days = (int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_REQUEST_RECEIVE_REVIEW) ?? 0);
            UsageRequest request;
            // Transaction giữ khoá cấp số tới lúc lưu; cùng khoá và dãy số với phiếu đọc / sao
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                _khoDbContext.Database.ExecuteSqlRaw(UsageRequestConst.CREATE_LOCK_SQL);
                var number = _khoDbContext.UsageRequests.IgnoreQueryFilters()
                    .Count(r => r.Code.StartsWith(String.Format(UsageRequestConst.CODE_PREFIX_FORMAT, now.Year))) + 1;
                request = new UsageRequest
                {
                    Code = String.Format(CultureInfo.InvariantCulture, UsageRequestConst.CODE_FORMAT, now.Year, number),
                    ReaderUserId = currentUserId,
                    Kind = UsageRequestConst.KIND_INFO,
                    Purpose = purpose,
                    InfoForm = dto.InfoForm,
                    InfoTopic = topic,
                    InfoDescription = description,
                    CatalogFields = catalogFields,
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
                _khoDbContext.UsageRequestItems.AddRange(dossiers.Select(d => new UsageRequestItem
                {
                    RequestId = request.Id,
                    DossierId = d.Id,
                    ModeSnapshot = d.Mode,
                    Status = UsageRequestConst.ITEM_STATUS_WAITING,
                    CreatedBy = currentUserId,
                    CreatedDate = now,
                }));
                AddHistory(request.Id, null, request.Status, null, currentUserId);
                AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_CREATE, String.Format(UsageRequestConst.AUDIT_INFO_CREATE_FORMAT, request.Code), null,
                    new { request.Code, request.InfoForm, request.InfoTopic, request.CatalogFields, request.Deadline, DossierIds = dossierIds });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            await NotifyAsync(request, NotificationConst.TYPE_USAGE_INFO_SUBMITTED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW), true,
                request.Deadline.ToString(UsageRequestConst.DATE_FORMAT, CultureInfo.InvariantCulture));
            return new CreateUsageRequestResultDto { Id = request.Id, Code = request.Code, Deadline = request.Deadline };
        }

        // Viên chức xét (TT05 Đ46): Từ chối bắt lý do; Đồng ý mà còn hồ sơ có điều kiện chưa trình thì trình QLNN (Đ36.1d), QLNN trả lời xong
        // viên chức Đồng ý lần nữa mới tiếp nhận. Hồ sơ QLNN không đồng ý không dùng để kết xuất, độc giả thấy lý do ở dòng hồ sơ đó
        public async Task<ReviewUsageInfoResultDto> Review(int id, ReviewUsageInfoRequestDto dto)
        {
            _logger.LogInformation($"{nameof(Review)} id={id}, agree={dto.Agree}");
            var currentUserId = getCurrentUserId();
            var reason = StringUtils.TrimToNull(dto.Reason);
            CheckTextLengths((reason, UsageRequestConst.OPINION_MAX_LENGTH, UsageRequestConst.LABEL_REASON));
            if (!dto.Agree && reason == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorRequestRejectReasonRequired);
            }
            UsageRequest request;
            var stateCount = 0;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetInfoRequest(id);
                if (!UsageRequestConst.OPEN_STATUSES.Contains(request.Status))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotReviewable);
                }
                var items = _khoDbContext.UsageRequestItems.Where(i => i.RequestId == id).ToList();
                if (items.Any(i => i.Status == UsageRequestConst.ITEM_STATUS_AT_STATE))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoAtState);
                }
                var now = GetVietnamTime();
                var fromStatus = request.Status;
                if (!dto.Agree)
                {
                    AddHistory(id, fromStatus, UsageRequestConst.STATUS_REJECTED, String.Format(UsageRequestConst.HISTORY_INFO_REJECTED_FORMAT, reason), currentUserId);
                    request.Status = UsageRequestConst.STATUS_REJECTED;
                }
                else
                {
                    var toState = items.Where(i => i.ModeSnapshot == PublishConst.MODE_CONDITIONAL && i.StateSubmittedDate == null).ToList();
                    if (toState.Count > 0)
                    {
                        foreach (var item in toState)
                        {
                            item.Status = UsageRequestConst.ITEM_STATUS_AT_STATE;
                            item.ReviewedBy = currentUserId;
                            item.ReviewedDate = now;
                            item.StateSubmittedDate = now;
                            item.ModifiedBy = currentUserId;
                            item.ModifiedDate = now;
                        }
                        stateCount = toState.Count;
                        request.Status = UsageRequestConst.STATUS_REVIEWING;
                        AddHistory(id, fromStatus, request.Status, String.Format(UsageRequestConst.HISTORY_SUBMIT_STATE_FORMAT, stateCount), currentUserId);
                    }
                    else
                    {
                        // Tiếp nhận thì kết quả xét từng hồ sơ được công bố cho độc giả (độc giả chỉ thấy dòng có ApprovedDate)
                        foreach (var item in items)
                        {
                            if (item.Status == UsageRequestConst.ITEM_STATUS_WAITING)
                            {
                                item.Status = UsageRequestConst.ITEM_STATUS_AGREED;
                                item.ReviewedBy = currentUserId;
                                item.ReviewedDate = now;
                            }
                            item.ApprovedBy = currentUserId;
                            item.ApprovedDate = now;
                            item.ModifiedBy = currentUserId;
                            item.ModifiedDate = now;
                        }
                        request.Status = UsageRequestConst.STATUS_PROCESSING;
                        AddHistory(id, fromStatus, request.Status, UsageRequestConst.HISTORY_INFO_ACCEPTED, currentUserId);
                    }
                }
                request.ModifiedBy = currentUserId;
                request.ModifiedDate = now;
                AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(UsageRequestConst.AUDIT_INFO_REVIEW_FORMAT, request.Code, UsageRequestConst.STATUS_NAMES[request.Status]),
                    new { Status = fromStatus }, new { request.Status, Reason = reason, StateSubmittedCount = stateCount });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            if (stateCount > 0)
            {
                await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_STATE_SUBMITTED,
                    _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE), false,
                    String.Format(UsageRequestConst.HISTORY_SUBMIT_STATE_FORMAT, stateCount));
            }
            else
            {
                var message = request.Status == UsageRequestConst.STATUS_REJECTED
                    ? String.Format(UsageRequestConst.HISTORY_INFO_REJECTED_FORMAT, reason)
                    : UsageRequestConst.STATUS_NAMES[request.Status];
                await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_STATUS, [request.ReaderUserId], false, message);
            }
            return new ReviewUsageInfoResultDto { Status = request.Status, StateSubmittedCount = stateCount };
        }

        // Viên chức lưu kết quả kết xuất ngoài hệ thống (Đ47.1–2): thay PDF, thêm / bỏ tệp kèm, ghi chỉ dẫn địa chỉ lưu trữ.
        // Tệp mới tải lên trước, lưu lỗi thì xoá tệp mới; lưu xong mới xoá tệp bị thay
        public async Task UploadResult(int id, UploadUsageInfoResultDto dto)
        {
            _logger.LogInformation($"{nameof(UploadResult)} id={id}, file={dto.File?.FileName}, extras={dto.Extras.Count}, remove={dto.RemoveExtraObjectKeys.Count}");
            var currentUserId = getCurrentUserId();
            var note = StringUtils.TrimToNull(dto.Note);
            CheckTextLengths((note, UsageRequestConst.RESULT_NOTE_MAX_LENGTH, UsageRequestConst.LABEL_RESULT_NOTE));
            if (GetInfoRequest(id).Status != UsageRequestConst.STATUS_PROCESSING)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotProcessing);
            }
            if (dto.File != null)
            {
                await CheckResultFileAsync(dto.File, Path.GetExtension(dto.File.FileName).Equals(UsageRequestConst.RESULT_PDF_EXTENSION, StringComparison.OrdinalIgnoreCase), PdfSignature);
            }
            foreach (var extra in dto.Extras)
            {
                await CheckResultFileAsync(extra, UsageRequestConst.RESULT_EXTRA_MIME_TYPES.ContainsKey(Path.GetExtension(extra.FileName)), ZipSignature);
            }

            var uploadedKeys = new List<string>();
            var replacedKeys = new List<string>();
            try
            {
                UsageInfoExtraFileDto? newFile = null;
                if (dto.File != null)
                {
                    newFile = await UploadResultFileAsync(id, dto.File, UsageRequestConst.RESULT_PDF_CONTENT_TYPE);
                    uploadedKeys.Add(newFile.ObjectKey);
                }
                var newExtras = new List<UsageInfoExtraFileDto>();
                foreach (var extra in dto.Extras)
                {
                    var uploaded = await UploadResultFileAsync(id, extra, UsageRequestConst.RESULT_EXTRA_MIME_TYPES[Path.GetExtension(extra.FileName)]);
                    uploadedKeys.Add(uploaded.ObjectKey);
                    newExtras.Add(uploaded);
                }
                using (var transaction = _khoDbContext.Database.BeginTransaction())
                {
                    LockRequest(id);
                    var request = GetInfoRequest(id);
                    if (request.Status != UsageRequestConst.STATUS_PROCESSING)
                    {
                        throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotProcessing);
                    }
                    var extras = request.ResultExtraObjectKeys == null ? [] : JsonSerializer.Deserialize<List<UsageInfoExtraFileDto>>(request.ResultExtraObjectKeys)!;
                    if (dto.RemoveExtraObjectKeys.Any(k => extras.All(e => e.ObjectKey != k)))
                    {
                        throw new UserFriendlyException(ErrorCodes.UsageErrorInfoResultFileNotFound);
                    }
                    replacedKeys.AddRange(dto.RemoveExtraObjectKeys);
                    extras = extras.Where(e => !dto.RemoveExtraObjectKeys.Contains(e.ObjectKey)).Concat(newExtras).ToList();
                    if (extras.Count > UsageRequestConst.RESULT_EXTRAS_LIMIT)
                    {
                        throw new UserFriendlyException(ErrorCodes.UsageErrorInfoResultFileInvalid);
                    }
                    if (newFile != null)
                    {
                        if (request.ResultObjectKey != null)
                        {
                            replacedKeys.Add(request.ResultObjectKey);
                        }
                        request.ResultObjectKey = newFile.ObjectKey;
                        request.ResultFileName = newFile.FileName;
                    }
                    var now = GetVietnamTime();
                    request.ResultExtraObjectKeys = extras.Count == 0 ? null : JsonSerializer.Serialize(extras);
                    request.ResultNote = note;
                    request.ModifiedBy = currentUserId;
                    request.ModifiedDate = now;
                    AddHistory(id, request.Status, request.Status, UsageRequestConst.HISTORY_INFO_RESULT_UPLOADED, currentUserId);
                    AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_INFO_UPLOAD_FORMAT, request.Code), null,
                        new { request.ResultFileName, Extras = extras.Select(e => e.FileName), request.ResultNote });
                    _khoDbContext.SaveChanges();
                    transaction.Commit();
                }
            }
            catch
            {
                foreach (var key in uploadedKeys)
                {
                    await _fileStorageExternal.DeleteAsync(key);
                }
                throw;
            }
            foreach (var key in replacedKeys)
            {
                await _fileStorageExternal.DeleteAsync(key);
            }
        }

        // URL tạm mở tệp kết quả cho viên chức / Lãnh đạo: không truyền khoá là tệp PDF (bản đã ký nếu có), truyền khoá là một tệp kèm
        public string FindResultFileUrl(int id, string? objectKey)
        {
            _logger.LogInformation($"{nameof(FindResultFileUrl)} id={id}, objectKey={objectKey}");
            var request = GetInfoRequest(id);
            string? key;
            string? fileName;
            if (objectKey == null)
            {
                key = request.ResultSignedObjectKey ?? request.ResultObjectKey;
                fileName = request.ResultFileName;
            }
            else
            {
                var extra = (request.ResultExtraObjectKeys == null ? [] : JsonSerializer.Deserialize<List<UsageInfoExtraFileDto>>(request.ResultExtraObjectKeys)!)
                    .FirstOrDefault(e => e.ObjectKey == objectKey);
                key = extra?.ObjectKey;
                fileName = extra?.FileName;
            }
            if (key == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorInfoResultFileNotFound);
            }
            return _fileStorageExternal.GetTemporaryUrl(key, fileName ?? Path.GetFileName(key), TimeSpan.FromMinutes(UsageRequestConst.RESULT_URL_MINUTES), true);
        }

        // Trình Lãnh đạo phê duyệt kết quả (Đ47.3); phải có tệp PDF
        public async Task SubmitResult(int id)
        {
            _logger.LogInformation($"{nameof(SubmitResult)} id={id}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetInfoRequest(id);
                if (request.Status != UsageRequestConst.STATUS_PROCESSING)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotProcessing);
                }
                if (request.ResultObjectKey == null)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoResultMissing);
                }
                AddHistory(id, request.Status, UsageRequestConst.STATUS_RESULT_PENDING, null, currentUserId);
                request.Status = UsageRequestConst.STATUS_RESULT_PENDING;
                request.ModifiedBy = currentUserId;
                request.ModifiedDate = GetVietnamTime();
                AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_INFO_SUBMIT_FORMAT, request.Code),
                    new { Status = UsageRequestConst.STATUS_PROCESSING }, new { request.Status });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_INFO_RESULT_SUBMITTED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_INFO_APPROVE),
                false, UsageRequestConst.INFO_FORM_NAMES.GetValueOrDefault(request.InfoForm ?? 0));
        }

        // Lãnh đạo duyệt kết quả (Đ47.3). Trích xuất / tổng hợp phải xác thực (Đ44.2b, 44.3a): duyệt xong tạo lô ký, ký xong mới trả.
        // Danh mục trả ngay. Lô ký lỗi thì phiếu vẫn đã duyệt, Lãnh đạo tạo lại lô ký
        public async Task<ApproveUsageInfoResultResultDto> ApproveResult(int id, ApproveUsageInfoResultDto dto)
        {
            _logger.LogInformation($"{nameof(ApproveResult)} id={id}, templateId={dto.TemplateId}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            UsageCopy? copy = null;
            bool mustSign;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetInfoRequest(id);
                if (request.Status != UsageRequestConst.STATUS_RESULT_PENDING || request.ResultApprovedDate != null)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotPendingApproval);
                }
                mustSign = UsageRequestConst.INFO_SIGNED_FORMS.Contains(request.InfoForm ?? 0);
                if (mustSign && dto.TemplateId == null)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoTemplateRequired);
                }
                var now = GetVietnamTime();
                request.ResultApprovedBy = currentUserId;
                request.ResultApprovedDate = now;
                request.ModifiedBy = currentUserId;
                request.ModifiedDate = now;
                AddHistory(id, request.Status, request.Status, UsageRequestConst.HISTORY_INFO_RESULT_APPROVED, currentUserId);
                if (!mustSign)
                {
                    copy = FinishResult(request, currentUserId);
                }
                AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_INFO_APPROVE_FORMAT, request.Code), null,
                    new { request.ResultApprovedDate, request.Status, MustSign = mustSign });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            if (mustSign)
            {
                var signing = await CreateSigningBatch(id, new CreateUsageInfoSigningBatchDto { TemplateId = dto.TemplateId!.Value });
                return new ApproveUsageInfoResultResultDto { Status = request.Status, SigningBatchId = signing.SigningBatchId };
            }
            if (copy != null)
            {
                await _usageCopyService.NotifyCopiesReady(request, [copy], currentUserId);
            }
            else
            {
                await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_RESULT, [request.ReaderUserId], false, UsageRequestConst.HISTORY_INFO_RESULT_APPROVED);
            }
            return new ApproveUsageInfoResultResultDto { Status = request.Status };
        }

        // Tạo lô ký tệp PDF kết quả đã duyệt, chưa ký; dùng khi duyệt và khi lô trước lỗi / bị huỷ
        public async Task<UsageInfoSigningBatchResultDto> CreateSigningBatch(int id, CreateUsageInfoSigningBatchDto dto)
        {
            _logger.LogInformation($"{nameof(CreateSigningBatch)} id={id}, templateId={dto.TemplateId}");
            var currentUserId = getCurrentUserId();
            var request = GetInfoRequest(id);
            if (request.Status != UsageRequestConst.STATUS_RESULT_PENDING || request.ResultApprovedDate == null || request.ResultSignedObjectKey != null
                || !UsageRequestConst.INFO_SIGNED_FORMS.Contains(request.InfoForm ?? 0) || request.ResultObjectKey == null)
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotSignable);
            }
            var signingBatchId = await _systemSigningService.CreateBatch(new CreateSystemSigningBatchDto
            {
                TemplateId = dto.TemplateId,
                SignedFolderName = String.Format(UsageRequestConst.INFO_SIGNING_FOLDER_FORMAT, request.Code),
                Sources =
                [
                    new SystemSigningSourceDto
                    {
                        RefType = SystemSigningConst.REF_TYPE_USAGE_INFO_RESULT,
                        RefId = request.Id,
                        FileName = String.Format(UsageCopyConst.INFO_RESULT_FILE_NAME_FORMAT, request.Code),
                        SourceObjectKey = request.ResultObjectKey,
                    },
                ],
            });
            request.ResultSigningBatchId = signingBatchId;
            request.ModifiedBy = currentUserId;
            request.ModifiedDate = GetVietnamTime();
            AddHistory(id, request.Status, request.Status, String.Format(UsageRequestConst.HISTORY_INFO_SIGNING_FORMAT, signingBatchId), currentUserId);
            AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_INFO_SIGNING_FORMAT, request.Code, signingBatchId),
                null, new { SigningBatchId = signingBatchId, dto.TemplateId });
            _khoDbContext.SaveChanges();
            return new UsageInfoSigningBatchResultDto { SigningBatchId = signingBatchId };
        }

        // Lãnh đạo trả lại kết quả cho viên chức sửa (bắt lý do); phiếu về Đang xử lý
        public async Task ReturnResult(int id, ReturnUsageInfoResultDto dto)
        {
            _logger.LogInformation($"{nameof(ReturnResult)} id={id}");
            var currentUserId = getCurrentUserId();
            var reason = StringUtils.TrimToNull(dto.Reason) ?? throw new UserFriendlyException(ErrorCodes.UsageErrorRequestReturnReasonRequired);
            CheckTextLengths((reason, UsageRequestConst.OPINION_MAX_LENGTH, UsageRequestConst.LABEL_REASON));
            UsageRequest request;
            string note;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetInfoRequest(id);
                if (request.Status != UsageRequestConst.STATUS_RESULT_PENDING || request.ResultApprovedDate != null)
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotPendingApproval);
                }
                note = String.Format(UsageRequestConst.HISTORY_INFO_RESULT_RETURNED_FORMAT, reason);
                AddHistory(id, request.Status, UsageRequestConst.STATUS_PROCESSING, note, currentUserId);
                request.Status = UsageRequestConst.STATUS_PROCESSING;
                request.ModifiedBy = currentUserId;
                request.ModifiedDate = GetVietnamTime();
                AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_INFO_RETURN_FORMAT, request.Code),
                    new { Status = UsageRequestConst.STATUS_RESULT_PENDING }, new { request.Status, Reason = reason });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_INFO_RESULT_RETURNED, _permissionService.FindUserIdsWithPermission(PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW),
                false, note);
        }

        // Cách nhận bản giấy: viên chức in, trả ngoài hệ thống rồi ghi Đã trả; kết quả phải đã duyệt (và đã ký nếu bắt buộc)
        public async Task DeliverPaper(int id)
        {
            _logger.LogInformation($"{nameof(DeliverPaper)} id={id}");
            var currentUserId = getCurrentUserId();
            UsageRequest request;
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                LockRequest(id);
                request = GetInfoRequest(id);
                var mustSign = UsageRequestConst.INFO_SIGNED_FORMS.Contains(request.InfoForm ?? 0);
                if (request.DeliveryMethod is not (UsageRequestConst.DELIVERY_PICKUP or UsageRequestConst.DELIVERY_POST)
                    || request.Status != UsageRequestConst.STATUS_RESULT_PENDING || request.ResultApprovedDate == null
                    || (mustSign && request.ResultSignedObjectKey == null))
                {
                    throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotPaperDeliverable);
                }
                AddHistory(id, request.Status, UsageRequestConst.STATUS_DONE, UsageRequestConst.HISTORY_INFO_PAPER_DELIVERED, currentUserId);
                request.Status = UsageRequestConst.STATUS_DONE;
                request.ModifiedBy = currentUserId;
                request.ModifiedDate = GetVietnamTime();
                AddAuditLog(UsageRequestConst.ACTION_INFO, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(UsageRequestConst.AUDIT_INFO_DELIVER_FORMAT, request.Code),
                    new { Status = UsageRequestConst.STATUS_RESULT_PENDING }, new { request.Status });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }
            await NotifyAsync(request, NotificationConst.TYPE_USAGE_REQUEST_STATUS, [request.ReaderUserId], false, UsageRequestConst.HISTORY_INFO_PAPER_DELIVERED);
        }

        // Trả kết quả theo cách nhận (Đ47.4): qua tài khoản / thư điện tử thì tạo bản tải (UsageCopy Kind 6, hạn tải và xoá như bản sao) và đóng phiếu;
        // bản giấy thì chờ viên chức ghi Đã trả. Không SaveChanges: gọi từ duyệt kết quả và từ nhận bản ký (runner lưu)
        public UsageCopy? FinishResult(UsageRequest request, string? userId)
        {
            if (request.DeliveryMethod is not (UsageRequestConst.DELIVERY_ACCOUNT or UsageRequestConst.DELIVERY_EMAIL))
            {
                return null;
            }
            var now = GetVietnamTime();
            var downloadUntil = now.Date.AddDays((int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_COPY_DOWNLOAD_DURATION) ?? 0));
            var copy = new UsageCopy
            {
                RequestId = request.Id,
                Kind = UsageCopyConst.KIND_INFO_RESULT,
                ObjectKey = request.ResultObjectKey,
                SignedObjectKey = request.ResultSignedObjectKey,
                SigningBatchId = request.ResultSigningBatchId,
                IssuedBy = userId ?? AuditLogConstants.SYSTEM_USER,
                IssuedDate = now,
                DownloadUntil = downloadUntil,
                PurgeDate = downloadUntil.AddDays((int)(_businessRuleService.GetValue(BusinessRuleConst.CODE_READING_COPY_PURGE) ?? 0)),
                Status = UsageCopyConst.STATUS_READY,
                CreatedBy = userId,
                CreatedDate = now,
            };
            _khoDbContext.UsageCopies.Add(copy);
            AddHistory(request.Id, request.Status, UsageRequestConst.STATUS_DONE, UsageRequestConst.HISTORY_INFO_DELIVERED, userId);
            request.Status = UsageRequestConst.STATUS_DONE;
            request.ModifiedBy = userId;
            request.ModifiedDate = now;
            return copy;
        }

        private static async Task CheckResultFileAsync(IFormFile file, bool extensionAllowed, byte[] signature)
        {
            if (!extensionAllowed || file.Length == 0 || file.Length > UsageRequestConst.RESULT_FILE_MAX_BYTES
                || Path.GetFileName(file.FileName).Length > UsageRequestConst.FILE_NAME_MAX_LENGTH
                || !await FileUtils.HasSignatureAsync(file.OpenReadStream(), signature))
            {
                throw new UserFriendlyException(ErrorCodes.UsageErrorInfoResultFileInvalid);
            }
        }

        private async Task<UsageInfoExtraFileDto> UploadResultFileAsync(int requestId, IFormFile file, string contentType)
        {
            var fileName = Path.GetFileName(file.FileName);
            var objectKey = String.Format(CultureInfo.InvariantCulture, UsageRequestConst.RESULT_OBJECT_KEY_FORMAT, requestId, Guid.NewGuid().ToString("N"),
                Path.GetExtension(fileName).ToLowerInvariant());
            await using (var content = file.OpenReadStream())
            {
                await _fileStorageExternal.UploadPrivateAsync(content, objectKey, contentType);
            }
            return new UsageInfoExtraFileDto { ObjectKey = objectKey, FileName = fileName };
        }

        private void LockRequest(int id)
        {
            _khoDbContext.Database.ExecuteSqlRaw(UsageRequestConst.REQUEST_LOCK_SQL, String.Format(CultureInfo.InvariantCulture, UsageRequestConst.REQUEST_LOCK_RESOURCE_FORMAT, id));
        }

        private UsageRequest GetInfoRequest(int id)
        {
            return _khoDbContext.UsageRequests.FirstOrDefault(r => r.Id == id && r.Kind == UsageRequestConst.KIND_INFO)
                ?? throw new UserFriendlyException(ErrorCodes.UsageErrorInfoNotFound);
        }

        private void AddHistory(int requestId, int? fromStatus, int toStatus, string? note, string? userId)
        {
            _khoDbContext.SubmissionStatusHistories.Add(new SubmissionStatusHistory
            {
                RefType = UsageRequestConst.REF_TYPE_USAGE_REQUEST,
                RefId = requestId,
                FromStatus = fromStatus,
                ToStatus = toStatus,
                Note = note,
                CreatedBy = userId,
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
