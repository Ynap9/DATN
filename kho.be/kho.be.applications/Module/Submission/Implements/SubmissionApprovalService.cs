using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.FormTemplate;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning;
using kho.be.applications.Module.DigitalSignature.Dtos.Tool;
using kho.be.applications.Module.DigitalSignature.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Receive;
using kho.be.applications.Module.Submission.Dtos.Registration;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.applications.Module.Packaging.Interfaces;
using kho.be.applications.Module.Submission.Dtos.Approval;
using kho.be.applications.Module.Submission.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.domain.Module.Submission.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Submission;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Submission.Implements
{
    // Phê duyệt thu nộp (TT05 Đ25): Lãnh đạo lưu trữ duyệt hoặc trả về đăng ký Đã trình; duyệt thì hồ sơ đạt vào kho, hồ sơ không đạt bị loại
    public class SubmissionApprovalService : BaseService, ISubmissionApprovalService
    {
        private readonly ISubmissionReceiveService _receiveService;
        private readonly IArchiveDossierService _archiveDossierService;
        private readonly IArchiveAipService _archiveAipService;
        private readonly IPreservationEventService _preservationEventService;
        private readonly INotificationService _notificationService;
        private readonly IFormTemplateService _formTemplateService;
        private readonly IFormTemplatePdfExternal _formTemplatePdfExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ISystemSigningService _systemSigningService;
        private readonly ISignatureToolService _signatureToolService;
        private readonly IPermissionService _permissionService;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IAgencyService _agencyService;
        private readonly IPackageConfigService _packageConfigService;
        private readonly IPackageArchiveExternal _packageArchiveExternal;
        private readonly ISearchIndexService _searchIndexService;

        public SubmissionApprovalService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SubmissionApprovalService> logger, IRequestContext requestContext,
            TimeProvider timeProvider, ISubmissionReceiveService receiveService, IArchiveDossierService archiveDossierService,
            IArchiveAipService archiveAipService, IPreservationEventService preservationEventService, INotificationService notificationService,
            IFormTemplateService formTemplateService, IFormTemplatePdfExternal formTemplatePdfExternal, IFileStorageExternal fileStorageExternal,
            ISystemSigningService systemSigningService, ISignatureToolService signatureToolService, IPermissionService permissionService,
            IBackgroundTaskService backgroundTaskService, IAgencyService agencyService, IPackageConfigService packageConfigService,
            IPackageArchiveExternal packageArchiveExternal, ISearchIndexService searchIndexService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backgroundTaskService = backgroundTaskService;
            _systemSigningService = systemSigningService;
            _signatureToolService = signatureToolService;
            _permissionService = permissionService;
            _formTemplateService = formTemplateService;
            _formTemplatePdfExternal = formTemplatePdfExternal;
            _fileStorageExternal = fileStorageExternal;
            _receiveService = receiveService;
            _archiveDossierService = archiveDossierService;
            _archiveAipService = archiveAipService;
            _preservationEventService = preservationEventService;
            _notificationService = notificationService;
            _agencyService = agencyService;
            _packageConfigService = packageConfigService;
            _packageArchiveExternal = packageArchiveExternal;
            _searchIndexService = searchIndexService;
        }

        // Đăng ký Đã trình / Hoàn thành, tìm theo mã / cơ quan, lọc trạng thái; cờ quá hạn phê duyệt
        public PagingResult<ViewApprovalRegistrationDto> FindApprovalPaging(FindPagingApprovalDto dto)
        {
            _logger.LogInformation($"{nameof(FindApprovalPaging)} dto={JsonSerializer.Serialize(dto)}");
            var today = GetVietnamTime().Date;
            var query = from r in _khoDbContext.SubmissionRegistrations
                        join a in _khoDbContext.Agencies.IgnoreQueryFilters() on r.AgencyId equals a.Id
                        where SubmissionApprovalConst.APPROVAL_STATUSES.Contains(r.Status)
                            && (dto.Status == null || r.Status == dto.Status)
                            && (dto.Year == null || r.Year == dto.Year)
                            && (String.IsNullOrEmpty(dto.Keyword) || (r.Code != null && r.Code.Contains(dto.Keyword)) || a.Name.Contains(dto.Keyword))
                        orderby r.Status, r.SubmittedForApprovalDate descending, r.Id descending
                        select new ViewApprovalRegistrationDto
                        {
                            Id = r.Id,
                            Code = r.Code,
                            AgencyName = a.Name,
                            SubmissionNo = r.SubmissionNo,
                            DossierCount = (from ac in _khoDbContext.Accessions
                                            join d in _khoDbContext.ArchiveDossiers on ac.Id equals d.AccessionId
                                            where ac.RegistrationId == r.Id
                                            select d.Id).Count(),
                            // Đăng ký đã trình thì mọi hồ sơ có kết quả: không đạt là Không tiếp nhận vì trùng hoặc có đánh giá Không đạt, còn lại là đạt
                            FailedCount = (from ac in _khoDbContext.Accessions
                                           join d in _khoDbContext.ArchiveDossiers on ac.Id equals d.AccessionId
                                           where ac.RegistrationId == r.Id
                                               && (d.DuplicateDecision == ArchiveConst.DUPLICATE_DECISION_REJECT
                                                   || _khoDbContext.SubmissionDocumentReviews.Any(v => v.DossierId == d.Id && !v.Deleted && v.Result == SubmissionConst.REVIEW_RESULT_FAILED))
                                           select d.Id).Count(),
                            Status = r.Status,
                            ReceivedDate = r.ReceivedDate,
                            SubmittedForApprovalDate = r.SubmittedForApprovalDate,
                            ApprovalDeadline = r.ApprovalDeadline,
                            IsOverdue = r.Status == SubmissionConst.REGISTRATION_STATUS_PROPOSED && r.ApprovalDeadline < today,
                            DecisionNo = r.DecisionNo,
                            DecisionDate = r.DecisionDate,
                            ApprovedDate = r.ApprovedDate,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            items.ForEach(item =>
            {
                item.StatusName = SubmissionConst.REGISTRATION_STATUS_NAMES.GetValueOrDefault(item.Status, String.Empty);
                item.PassedCount = item.DossierCount - item.FailedCount;
            });
            return new PagingResult<ViewApprovalRegistrationDto> { Items = items, TotalItems = total };
        }

        // Duyệt (TT05 Đ25.1, 25.3): hồ sơ đạt sang Đang lưu (áp lựa chọn Thay thế đã quyết khi xử lý), hồ sơ không đạt sang Không tiếp nhận,
        // đăng ký Hoàn thành kèm số / ngày quyết định. Sau khi lưu: dựng AIP hồ sơ đạt, báo cơ quan nộp và người tiếp nhận
        public async Task Approve(int registrationId, ApproveSubmissionDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(Approve)} registrationId={registrationId}, dto={JsonSerializer.Serialize(dto)}, userId={currentUserId}");
            var decisionNo = StringUtils.TrimToNull(dto.DecisionNo) ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorDecisionNoRequired);
            if (decisionNo.Length > SubmissionApprovalConst.DECISION_NO_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, String.Format(SubmissionApprovalConst.DECISION_NO_TOO_LONG_FORMAT, SubmissionApprovalConst.DECISION_NO_MAX_LENGTH));
            }
            var decisionDate = dto.DecisionDate?.Date ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorDecisionDateRequired);

            SubmissionRegistration registration;
            var passedIds = new List<int>();
            var replacedDossiers = new List<ArchiveDossier>();
            int failedCount;
            // Lý do transaction: khoá dòng đăng ký để không duyệt hai lần / duyệt cùng lúc trả về; hồ sơ, sự kiện PREMIS và đăng ký cùng lưu
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                registration = LockProposedRegistration(registrationId);
                var results = _receiveService.FindDossierResults(registration.Id);
                if (results.Any(r => r.Result == null))
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorReviewIncomplete);
                }
                var passed = results.Where(r => r.Result == SubmissionConst.REVIEW_RESULT_PASSED).ToList();
                var failed = results.Where(r => r.Result == SubmissionConst.REVIEW_RESULT_FAILED).ToList();
                failedCount = failed.Count;
                // Hồ sơ đạt không Thay thế mà đã có hồ sơ Đang lưu cùng mã (vào kho sau lúc quyết trùng): vào kho sẽ ra hai hồ sơ cùng mã
                var newCodes = passed.Where(r => r.DuplicateDecision != ArchiveConst.DUPLICATE_DECISION_REPLACE).Select(r => r.FileCode).ToList();
                var passedAll = passed.Select(r => r.Id).ToList();
                var activeCodes = _khoDbContext.ArchiveDossiers
                    .Where(d => newCodes.Contains(d.FileCode) && d.Status == ArchiveConst.STATUS_ACTIVE && !passedAll.Contains(d.Id))
                    .Select(d => d.FileCode).Distinct().ToList();
                if (activeCodes.Count > 0)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorApprovalFileCodeActive,
                        String.Format(SubmissionApprovalConst.FILE_CODE_ACTIVE_FORMAT, String.Join(", ", activeCodes)));
                }

                var now = GetVietnamTime();
                var ids = results.Select(r => r.Id).ToList();
                var dossiers = _khoDbContext.ArchiveDossiers.Where(d => ids.Contains(d.Id)).ToDictionary(d => d.Id);
                var eventDetail = String.Format(SubmissionApprovalConst.EVENT_APPROVED_FORMAT, registration.Code, decisionNo,
                    decisionDate.ToString(SubmissionApprovalConst.DATE_FORMAT, CultureInfo.InvariantCulture));
                // Thay thế trước: hồ sơ cũ phải ra khỏi Đang lưu (đã lưu ngay trong ReplaceOldDossier) trước khi hồ sơ mới cùng mã vào
                foreach (var result in passed.Where(r => r.DuplicateDecision == ArchiveConst.DUPLICATE_DECISION_REPLACE))
                {
                    var oldDossier = _archiveDossierService.ReplaceOldDossier(dossiers[result.Id], result.DecisionNote ?? String.Empty, currentUserId, now);
                    if (oldDossier != null)
                    {
                        replacedDossiers.Add(oldDossier);
                    }
                }
                foreach (var result in passed)
                {
                    var dossier = dossiers[result.Id];
                    dossier.Status = ArchiveConst.STATUS_ACTIVE;
                    dossier.AipOutdated = true;
                    dossier.ModifiedBy = currentUserId;
                    dossier.ModifiedDate = now;
                    _preservationEventService.Add(dossier.Id, PreservationEventConst.OBJECT_DOSSIER, dossier.Id, PreservationEventConst.TYPE_ACCESSION,
                        eventDetail, PreservationEventConst.OUTCOME_SUCCESS, currentUserId);
                    _searchIndexService.Enqueue(dossier.Id);
                    passedIds.Add(dossier.Id);
                }
                // Hồ sơ không đạt giữ tệp để cơ quan nộp tải lại phần trả lại (TT05 Đ25.4b)
                foreach (var result in failed)
                {
                    var dossier = dossiers[result.Id];
                    dossier.Status = ArchiveConst.STATUS_REJECTED;
                    dossier.ModifiedBy = currentUserId;
                    dossier.ModifiedDate = now;
                }

                // Văn bản phê duyệt ở trạng thái Nháp, sinh sau khi nhập ô tay; Biên bản trả lại chỉ khi có hồ sơ không đạt (TT05 Đ25.4),
                // Biên bản nhận gói chỉ khi nộp trực tiếp mà bước nộp chưa lập (TT05 Đ22.2đ)
                foreach (var kind in SubmissionApprovalConst.MINUTES_KIND_NAMES.Keys
                    .Where(k => (k != SubmissionApprovalConst.MINUTES_KIND_RETURN || failed.Count > 0)
                        && (k != SubmissionApprovalConst.MINUTES_KIND_HANDOVER_PACKAGE 
                            || (registration.SubmitMethod == SubmissionConst.SUBMIT_METHOD_DIRECT && String.IsNullOrEmpty(registration.HandoverJson)))))
                {
                    _khoDbContext.SubmissionMinutes.Add(new SubmissionMinutes
                    {
                        RegistrationId = registration.Id,
                        Kind = kind,
                        Status = SubmissionApprovalConst.MINUTES_STATUS_DRAFT,
                        CreatedBy = currentUserId,
                        CreatedDate = now,
                    });
                }

                var fromStatus = registration.Status;
                registration.Status = SubmissionConst.REGISTRATION_STATUS_COMPLETED;
                registration.DecisionNo = decisionNo;
                registration.DecisionDate = decisionDate;
                registration.ApprovedBy = currentUserId;
                registration.ApprovedDate = now;
                registration.ModifiedBy = currentUserId;
                registration.ModifiedDate = now;
                AddHistory(registration.Id, fromStatus, registration.Status, String.Format(SubmissionApprovalConst.HISTORY_APPROVED_FORMAT, decisionNo,
                    decisionDate.ToString(SubmissionApprovalConst.DATE_FORMAT, CultureInfo.InvariantCulture)), currentUserId, now);
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_APPROVAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(SubmissionApprovalConst.AUDIT_APPROVE_FORMAT, registration.Code, decisionNo), new { Status = fromStatus },
                    new
                    {
                        registration.Status,
                        registration.DecisionNo,
                        registration.DecisionDate,
                        PassedDossierIds = passedIds,
                        FailedDossierIds = failed.Select(r => r.Id).ToList(),
                        ReplacedDossierIds = replacedDossiers.Select(d => d.Id).ToList(),
                    });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            // Ngoài transaction: tác vụ nền và thông báo không được làm hỏng quyết định đã lưu
            foreach (var dossierId in passedIds)
            {
                try
                {
                    _archiveAipService.EnqueueBuild(dossierId, Guid.NewGuid());
                }
                catch (Exception ex)
                {
                    // Hồ sơ còn AipOutdated nên viên chức bấm Cập nhật AIP sau được
                    _logger.LogError(ex, $"{nameof(Approve)} enqueue AIP dossierId={dossierId}");
                }
            }
            if (failedCount > 0)
            {
                try
                {
                    EnqueueReturnZip(registration);
                }
                catch (Exception ex)
                {
                    // Cơ quan nộp / Lãnh đạo bấm tạo lại ZIP được
                    _logger.LogError(ex, $"{nameof(Approve)} enqueue return zip registrationId={registration.Id}");
                }
            }
            foreach (var oldDossier in replacedDossiers)
            {
                await _archiveDossierService.NotifyDisposalReviewAsync(oldDossier, currentUserId);
            }
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_SUBMISSION_APPROVED,
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = _agencyService.FindActiveUserIds(registration.AgencyId).Union(registration.ReceivedBy != null ? [registration.ReceivedBy] : []).ToList(),
                IncludeAdmins = false,
                ActorUserId = currentUserId,
                ExcludeActor = true,
                SubjectName = registration.Code,
                ErrorMessage = String.Format(NotificationConst.BODY_SUBMISSION_APPROVED_RESULT_FORMAT, passedIds.Count, failedCount),
            });
        }

        // Trả về xử lý tiếp: đăng ký Đã trình về Đang xử lý, bắt lý do (ghi lịch sử); báo viên chức tiếp nhận
        public async Task SendBack(int registrationId, SendBackSubmissionDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(SendBack)} registrationId={registrationId}, userId={currentUserId}");
            var reason = StringUtils.TrimToNull(dto.Reason) ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorSendBackReasonRequired);
            if (reason.Length > SubmissionApprovalConst.SEND_BACK_REASON_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    String.Format(SubmissionApprovalConst.SEND_BACK_REASON_TOO_LONG_FORMAT, SubmissionApprovalConst.SEND_BACK_REASON_MAX_LENGTH));
            }
            SubmissionRegistration registration;
            // Lý do transaction: khoá dòng đăng ký để trả về không chạy cùng lúc với duyệt
            using (var transaction = _khoDbContext.Database.BeginTransaction())
            {
                registration = LockProposedRegistration(registrationId);
                var now = GetVietnamTime();
                var fromStatus = registration.Status;
                registration.Status = SubmissionConst.REGISTRATION_STATUS_PROCESSING;
                registration.ModifiedBy = currentUserId;
                registration.ModifiedDate = now;
                AddHistory(registration.Id, fromStatus, registration.Status, String.Format(SubmissionApprovalConst.HISTORY_SENT_BACK_FORMAT, reason), currentUserId, now);
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_APPROVAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    String.Format(SubmissionApprovalConst.AUDIT_SEND_BACK_FORMAT, registration.Code), new { Status = fromStatus },
                    new { registration.Status, Reason = reason });
                _khoDbContext.SaveChanges();
                transaction.Commit();
            }

            if (registration.ReceivedBy != null)
            {
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_SUBMISSION_SENT_BACK,
                    RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                    RefId = registration.Id.ToString(CultureInfo.InvariantCulture),
                    UserIds = [registration.ReceivedBy],
                    IncludeAdmins = false,
                    ActorUserId = currentUserId,
                    ExcludeActor = true,
                    SubjectName = registration.Code,
                    ErrorMessage = reason,
                });
            }
        }

        // Văn bản phê duyệt của đăng ký đã duyệt: trạng thái ký và ô nhập tay (đã lưu hoặc gợi ý)
        public List<ViewMinutesDto> FindMinutes(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindMinutes)} registrationId={registrationId}");
            var registration = GetApprovedRegistration(registrationId);
            var context = BuildMinutesContext(registration);
            var views = FindApplicableMinutesQuery(registration).OrderBy(m => m.Kind).ToList().Select(m => ToView(m, context)).ToList();
            var ids = views.Select(v => v.Id).ToList();
            // Người lưu trữ ký là người tạo lô ký đã áp vào văn bản; ký lại thì lấy lần áp gần nhất
            var signings = (from i in _khoDbContext.SystemSigningItems
                            join b in _khoDbContext.SigningBatches.IgnoreQueryFilters() on i.SigningBatchId equals b.Id
                            join u in _khoDbContext.Users on b.CreatedBy equals u.Id into users
                            from u in users.DefaultIfEmpty()
                            where i.RefType == SystemSigningConst.REF_TYPE_SUBMISSION_MINUTES && ids.Contains(i.RefId) && i.AppliedDate != null
                            orderby i.Id descending
                            select new { i.RefId, i.AppliedDate, UserName = u != null ? (u.FullName != null && u.FullName != String.Empty ? u.FullName : u.UserName) : null })
                           .ToList();
            // Bản cơ quan nộp ký do người sửa cuối tải lên: hai bên đã ký thì văn bản không sửa được nữa, chỉ tải lại bản khác
            var agencySigners = (from m in _khoDbContext.SubmissionMinutes
                                 join u in _khoDbContext.Users on m.ModifiedBy equals u.Id
                                 where ids.Contains(m.Id) && m.SignedByAgencyObjectKey != null
                                 select new { m.Id, UserName = u.FullName != null && u.FullName != String.Empty ? u.FullName : u.UserName })
                                .ToDictionary(x => x.Id, x => x.UserName);
            foreach (var view in views)
            {
                if (view.HasSignedFile)
                {
                    var signing = signings.FirstOrDefault(s => s.RefId == view.Id);
                    view.SignedByName = signing?.UserName;
                    view.SignedDate = signing?.AppliedDate;
                }
                if (view.HasAgencySignedFile)
                {
                    view.AgencySignedByName = agencySigners.GetValueOrDefault(view.Id);
                    view.AgencySignedDate = view.ModifiedDate;
                }
            }
            return views;
        }

        // Lưu ô nhập tay của một văn bản (ghi đè cả bộ); văn bản đã ký thì không sửa
        public ViewMinutesDto SaveMinutesInput(int minutesId, SaveMinutesInputDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(SaveMinutesInput)} minutesId={minutesId}, userId={currentUserId}");
            var minutes = _khoDbContext.SubmissionMinutes.FirstOrDefault(m => m.Id == minutesId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotFound);
            var registration = GetApprovedRegistration(minutes.RegistrationId);
            if (minutes.Status != SubmissionApprovalConst.MINUTES_STATUS_DRAFT)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesSigned);
            }
            var fields = SubmissionApprovalConst.MINUTES_INPUT_FIELDS[minutes.Kind];
            if (dto.Values.Keys.Any(k => !fields.Any(f => f.Key == k)))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesInputInvalid);
            }
            var values = dto.Values.Select(v => (v.Key, Value: StringUtils.TrimToNull(v.Value))).Where(v => v.Value != null).ToDictionary(v => v.Key, v => v.Value!);
            if (values.Values.Any(v => v.Length > SubmissionApprovalConst.MINUTES_INPUT_MAX_LENGTH))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    String.Format(SubmissionApprovalConst.MINUTES_INPUT_TOO_LONG_FORMAT, SubmissionApprovalConst.MINUTES_INPUT_MAX_LENGTH));
            }
            minutes.InputJson = JsonSerializer.Serialize(values);
            minutes.ModifiedBy = currentUserId;
            minutes.ModifiedDate = GetVietnamTime();
            _khoDbContext.SaveChanges();
            return ToView(minutes, BuildMinutesContext(registration));
        }

        // Sinh PDF văn bản Nháp từ mẫu N08 (một loại hoặc mọi loại chưa ký), lưu kho tệp; thiếu ô bắt buộc thì báo đủ mọi ô thiếu, không sinh gì
        public async Task<List<ViewMinutesDto>> GenerateMinutes(int registrationId, int? kind)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(GenerateMinutes)} registrationId={registrationId}, kind={kind}, userId={currentUserId}");
            var registration = GetApprovedRegistration(registrationId);
            var all = FindApplicableMinutesQuery(registration).OrderBy(m => m.Kind).ToList();
            var targets = all.Where(m => kind == null || m.Kind == kind).ToList();
            if (kind != null)
            {
                if (targets.Count == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotFound);
                }
                if (targets[0].Status != SubmissionApprovalConst.MINUTES_STATUS_DRAFT)
                {
                    throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesSigned);
                }
            }
            targets = targets.Where(m => m.Status == SubmissionApprovalConst.MINUTES_STATUS_DRAFT).ToList();
            var context = BuildMinutesContext(registration);
            if (targets.Count == 0)
            {
                return all.Select(m => ToView(m, context)).ToList();
            }
            var missing = targets
                .Select(m => (m.Kind, Labels: SubmissionApprovalConst.MINUTES_INPUT_FIELDS[m.Kind]
                    .Where(f => f.Required && FieldValue(m, f.Key, context) == null).Select(f => f.Label).ToList()))
                .Where(x => x.Labels.Count > 0)
                .Select(x => String.Format(SubmissionApprovalConst.MINUTES_MISSING_FORMAT, SubmissionApprovalConst.MINUTES_KIND_NAMES[x.Kind],
                    String.Join(SubmissionApprovalConst.FIELD_SEPARATOR, x.Labels)))
                .ToList();
            if (missing.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesInputMissing, String.Join(SubmissionApprovalConst.MINUTES_MISSING_SEPARATOR, missing));
            }

            var now = GetVietnamTime();
            var oldKeys = new List<string>();
            foreach (var minutes in targets)
            {
                // Dữ liệu mẫu của một văn bản: phần hệ thống tự có + ô nhập; Quyết định ghép thêm Báo cáo xử lý, Mục lục được duyệt, Danh sách không đạt
                var r = context.Registration;
                var passedDocs = context.Passed.Sum(d => d.DocumentCount);
                var failedDocs = context.Failed.Sum(d => d.DocumentCount);
                var data = new Dictionary<string, object?>
                {
                    [FormTemplateConst.FIELD_NGAY_LAP] = now.Date,
                    ["MaDangKy"] = r.Code,
                    ["MaCoQuanNop"] = context.AgencyCode,
                    ["TenCoQuanNop"] = context.AgencyName,
                    ["SoLanNop"] = r.SubmissionNo?.ToString(SubmissionConst.HANDOVER_SUBMISSION_NO_FORMAT, CultureInfo.InvariantCulture),
                    ["SoQuyetDinh"] = context.DecisionNoText,
                };
                switch (minutes.Kind)
                {
                    case SubmissionApprovalConst.MINUTES_KIND_DECISION:
                        data[FormTemplateConst.FIELD_SO_KY_HIEU] = r.DecisionNo;
                        data[FormTemplateConst.FIELD_NGAY_LAP] = r.DecisionDate;
                        data["TongSoDuocDuyet"] = Count(context.Passed.Count, passedDocs);
                        break;
                    case SubmissionApprovalConst.MINUTES_KIND_SUBMISSION:
                        data["TongSoTheoDangKy"] = String.Format(CultureInfo.InvariantCulture, SubmissionApprovalConst.CATALOG_COUNT_FORMAT, context.CatalogCount);
                        data["TongSoThuNop"] = Count(context.Passed.Count + context.Failed.Count, passedDocs + failedDocs);
                        data["TongSoDuocDuyet"] = Count(context.Passed.Count, passedDocs);
                        data["TongSoTraLai"] = Count(context.Failed.Count, failedDocs);
                        break;
                    case SubmissionApprovalConst.MINUTES_KIND_HANDOVER_PACKAGE:
                        data["TongSoTheoDangKy"] = String.Format(CultureInfo.InvariantCulture, SubmissionApprovalConst.CATALOG_COUNT_FORMAT, context.CatalogCount);
                        data["TongSoGiaoNhan"] = Count(context.Passed.Count + context.Failed.Count, passedDocs + failedDocs);
                        data["TongDungLuong"] = SubmissionReceiveService.FormatSize(context.Sizes.Values.Sum());
                        break;
                    case SubmissionApprovalConst.MINUTES_KIND_DELIVERY:
                        data["TongSoGiaoNhan"] = Count(context.Passed.Count, passedDocs);
                        data["TongDungLuong"] = SubmissionReceiveService.FormatSize(context.Passed.Sum(d => context.Sizes.GetValueOrDefault(d.Id)));
                        data["SoLuongMucLuc"] = SubmissionApprovalConst.CATALOG_QUANTITY;
                        data["MucLucHoSo"] = context.Passed.Select((d, i) => new[]
                        {
                            (i + 1).ToString(CultureInfo.InvariantCulture), d.FileCode, d.Title, context.YearRange(d.Id),
                            context.Pages.GetValueOrDefault(d.Id).ToString(CultureInfo.InvariantCulture), String.Empty,
                        }).ToList();
                        break;
                    case SubmissionApprovalConst.MINUTES_KIND_RETURN:
                        data["DanhSachTraLai"] = FailedRows(context);
                        break;
                }
                foreach (var field in SubmissionApprovalConst.MINUTES_INPUT_FIELDS[minutes.Kind])
                {
                    data[field.Key] = FieldValue(minutes, field.Key, context);
                }
                if (data.ContainsKey("GhiChu") && data["GhiChu"] == null)
                {
                    data["GhiChu"] = SubmissionConst.HANDOVER_NOTE_EMPTY;
                }

                var pdf = _formTemplateService.Render(SubmissionApprovalConst.MINUTES_TEMPLATE_CODES[minutes.Kind], data);
                if (minutes.Kind == SubmissionApprovalConst.MINUTES_KIND_DECISION)
                {
                    var subtitle = String.Format(SubmissionApprovalConst.APPENDIX_SUBTITLE_FORMAT, context.DecisionNoText);
                    var report = _formTemplateService.Render(FormTemplateConst.CODE_BC_XULY, _receiveService.BuildApprovedProcessReportData(r.Id));
                    var passedRows = context.Passed.Select((d, i) => new[]
                    {
                        (i + 1).ToString(CultureInfo.InvariantCulture), d.FileCode, d.Title, context.YearRange(d.Id), d.DocumentCount.ToString(CultureInfo.InvariantCulture),
                    }).ToList();
                    var passedList = _formTemplatePdfExternal.RenderList(SubmissionApprovalConst.APPENDIX_PASSED_TITLE, subtitle,
                        SubmissionApprovalConst.APPENDIX_PASSED_COLUMNS, SubmissionApprovalConst.APPENDIX_PASSED_WEIGHTS, OrEmpty(passedRows, SubmissionApprovalConst.APPENDIX_PASSED_COLUMNS.Count));
                    var failedList = _formTemplatePdfExternal.RenderList(SubmissionApprovalConst.APPENDIX_FAILED_TITLE, subtitle,
                        SubmissionApprovalConst.APPENDIX_FAILED_COLUMNS, SubmissionApprovalConst.APPENDIX_FAILED_WEIGHTS, OrEmpty(FailedRows(context), SubmissionApprovalConst.APPENDIX_FAILED_COLUMNS.Count));
                    pdf = _formTemplatePdfExternal.Merge([pdf, report, passedList, failedList]);
                }
                var objectKey = String.Format(SubmissionApprovalConst.MINUTES_OBJECT_KEY_FORMAT, registration.Id, minutes.Kind, Guid.NewGuid().ToString("N"));
                using (var stream = new MemoryStream(pdf))
                {
                    await _fileStorageExternal.UploadPrivateAsync(stream, objectKey, ArchiveConst.PDF_MIME_TYPE);
                }
                if (minutes.ObjectKey != null)
                {
                    oldKeys.Add(minutes.ObjectKey);
                }
                minutes.ObjectKey = objectKey;
                // Lô ký tạo trước đó chứa bản cũ: bản ký về sau không còn được nhận
                minutes.SigningBatchId = null;
                minutes.ModifiedBy = currentUserId;
                minutes.ModifiedDate = now;
            }
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_APPROVAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionApprovalConst.AUDIT_GENERATE_FORMAT, registration.Code), null,
                new { RegistrationId = registration.Id, Kinds = targets.Select(m => m.Kind).ToList() });
            _khoDbContext.SaveChanges();

            // Tệp bản trước không còn dòng nào trỏ tới; xoá lỗi chỉ để lại tệp mồ côi
            foreach (var key in oldKeys)
            {
                await _fileStorageExternal.DeleteAsync(key);
            }
            return all.Select(m => ToView(m, context)).ToList();
        }

        // Link tạm xem một bản của văn bản: bản sinh, bản lưu trữ đã ký hoặc bản hai bên đã ký. Cơ quan nộp chỉ xem văn bản lưu trữ đã ký
        // của đăng ký của mình
        public ViewArchiveFileUrlDto FindMinutesFileUrl(int minutesId, int version)
        {
            _logger.LogInformation($"{nameof(FindMinutesFileUrl)} minutesId={minutesId}, version={version}");
            var (minutes, registration, isAgency) = GetAccessibleMinutes(minutesId);
            if (isAgency && version == SubmissionApprovalConst.FILE_VERSION_GENERATED)
            {
                version = SubmissionApprovalConst.FILE_VERSION_SIGNED;
            }
            var (objectKey, suffix, errorCode) = version switch
            {
                SubmissionApprovalConst.FILE_VERSION_SIGNED => (minutes.SignedObjectKey, SubmissionApprovalConst.FILE_NAME_SIGNED_SUFFIX, ErrorCodes.SubmissionErrorMinutesNotArchiveSigned),
                SubmissionApprovalConst.FILE_VERSION_AGENCY_SIGNED => (minutes.SignedByAgencyObjectKey, SubmissionApprovalConst.FILE_NAME_AGENCY_SUFFIX, ErrorCodes.SubmissionErrorMinutesNotFound),
                _ => (minutes.ObjectKey, String.Empty, ErrorCodes.SubmissionErrorMinutesNotGenerated),
            };
            if (objectKey == null)
            {
                throw new UserFriendlyException(errorCode);
            }
            var fileName = MinutesFileName(minutes.Kind, registration, suffix);
            return new ViewArchiveFileUrlDto
            {
                Url = _fileStorageExternal.GetTemporaryUrl(objectKey, fileName, TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true),
                FileName = fileName,
            };
        }

        // Lô ký K02 cho một / nhiều văn bản đã sinh (TT05 Đ25.5: lưu trữ ký trước); trả id lô để mở màn Ký số
        public async Task<int> CreateSigningBatch(CreateMinutesSigningBatchDto dto)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(CreateSigningBatch)} minutesIds={String.Join(",", dto.MinutesIds)}, templateId={dto.TemplateId}, userId={currentUserId}");
            var ids = dto.MinutesIds.Distinct().ToList();
            var minutesList = _khoDbContext.SubmissionMinutes.Where(m => ids.Contains(m.Id)).OrderBy(m => m.RegistrationId).ThenBy(m => m.Kind).ToList();
            if (ids.Count == 0 || minutesList.Count != ids.Count)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotFound);
            }
            var registrations = minutesList.Select(m => m.RegistrationId).Distinct().ToDictionary(id => id, GetApprovedRegistration);
            if (minutesList.Any(m => m.ObjectKey == null))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotGenerated);
            }
            if (minutesList.Any(m => m.Status == SubmissionApprovalConst.MINUTES_STATUS_BOTH_SIGNED))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesBothSigned);
            }
            var first = registrations[minutesList[0].RegistrationId];
            var signingBatchId = await _systemSigningService.CreateBatch(new CreateSystemSigningBatchDto
            {
                TemplateId = dto.TemplateId,
                SignedFolderName = String.Format(SubmissionApprovalConst.SIGNED_FOLDER_FORMAT, first.Code ?? first.Id.ToString(CultureInfo.InvariantCulture)),
                Sources = minutesList.Select(m => new SystemSigningSourceDto
                {
                    RefType = SystemSigningConst.REF_TYPE_SUBMISSION_MINUTES,
                    RefId = m.Id,
                    FileName = MinutesFileName(m.Kind, registrations[m.RegistrationId]),
                    SourceObjectKey = m.ObjectKey!,
                }).ToList(),
            });
            var now = GetVietnamTime();
            foreach (var minutes in minutesList)
            {
                minutes.SigningBatchId = signingBatchId;
                minutes.ModifiedBy = currentUserId;
                minutes.ModifiedDate = now;
            }
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_APPROVAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionApprovalConst.AUDIT_SIGNING_BATCH_FORMAT, String.Join(SubmissionApprovalConst.FIELD_SEPARATOR, registrations.Values.Select(r => r.Code))),
                null, new { SigningBatchId = signingBatchId, MinutesIds = ids });
            _khoDbContext.SaveChanges();
            return signingBatchId;
        }

        // Văn bản phê duyệt cơ quan nộp thấy ở chi tiết đăng ký: những văn bản lưu trữ đã ký
        public List<ViewAgencyMinutesDto> FindAgencyMinutes(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindAgencyMinutes)} registrationId={registrationId}");
            GetAccessibleRegistration(registrationId);
            return _khoDbContext.SubmissionMinutes
                .Where(m => m.RegistrationId == registrationId && m.Status != SubmissionApprovalConst.MINUTES_STATUS_DRAFT)
                .OrderBy(m => m.Kind).ToList()
                .Select(m => new ViewAgencyMinutesDto
                {
                    Id = m.Id,
                    Kind = m.Kind,
                    KindName = SubmissionApprovalConst.MINUTES_KIND_NAMES[m.Kind],
                    Status = m.Status,
                    StatusName = SubmissionApprovalConst.MINUTES_STATUS_NAMES.GetValueOrDefault(m.Status, String.Empty),
                    NeedAgencySign = SubmissionApprovalConst.AGENCY_SIGN_KINDS.Contains(m.Kind),
                    HasAgencySignedFile = m.SignedByAgencyObjectKey != null,
                }).ToList();
        }

        // Cơ quan nộp tải lên biên bản giao nhận / trả lại đã ký thêm (TT05 Đ25.5): tệp phải là bản lưu trữ đã ký cộng chữ ký mới
        // (ký thêm giữ nguyên phần đã ký), kiểm bằng công cụ kiểm chữ ký; tải lại thì thay bản trước. Nộp trực tiếp thì lưu trữ được tải hộ
        public async Task UploadAgencySigned(int minutesId, IFormFile file, CancellationToken cancellationToken)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(UploadAgencySigned)} minutesId={minutesId}, fileName={file.FileName}, length={file.Length}, userId={currentUserId}");
            var (minutes, registration, isAgency) = GetAccessibleMinutes(minutesId);
            if (!isAgency && registration.SubmitMethod != SubmissionConst.SUBMIT_METHOD_DIRECT)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorDirectOnly);
            }
            if (!SubmissionApprovalConst.AGENCY_SIGN_KINDS.Contains(minutes.Kind))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNoAgencySign);
            }
            if (minutes.SignedObjectKey == null)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotArchiveSigned);
            }
            var archiveSigned = await _fileStorageExternal.DownloadAsync(minutes.SignedObjectKey, cancellationToken);
            byte[] pdf;
            await using (var content = file.OpenReadStream())
            {
                using var buffer = new MemoryStream();
                await content.CopyToAsync(buffer, cancellationToken);
                pdf = buffer.ToArray();
            }
            if (pdf.Length <= archiveSigned.Length || !pdf.AsSpan(0, archiveSigned.Length).SequenceEqual(archiveSigned))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorAgencySignedInvalid);
            }
            var archiveSignedFile = new FormFile(new MemoryStream(archiveSigned), 0, archiveSigned.Length, nameof(VerifySignatureDto.File), file.FileName);
            var archiveCount = (await _signatureToolService.Verify(new VerifySignatureDto { File = archiveSignedFile }, cancellationToken)).Reports.Count;
            var verify = await _signatureToolService.Verify(new VerifySignatureDto { File = file }, cancellationToken);
            if (verify.Message != null || verify.Reports.Count <= archiveCount
                || verify.Reports.Any(r => r.Conclusion == SignatureValidationConst.CONCLUSION_INVALID))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorAgencySignedInvalid);
            }

            var objectKey = String.Format(SubmissionApprovalConst.MINUTES_AGENCY_OBJECT_KEY_FORMAT, registration.Id, minutes.Kind, Guid.NewGuid().ToString("N"));
            using (var stream = new MemoryStream(pdf))
            {
                await _fileStorageExternal.UploadPrivateAsync(stream, objectKey, ArchiveConst.PDF_MIME_TYPE, cancellationToken);
            }
            var oldKey = minutes.SignedByAgencyObjectKey;
            minutes.SignedByAgencyObjectKey = objectKey;
            minutes.Status = SubmissionApprovalConst.MINUTES_STATUS_BOTH_SIGNED;
            minutes.ModifiedBy = currentUserId;
            minutes.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_APPROVAL, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(SubmissionApprovalConst.AUDIT_AGENCY_SIGNED_FORMAT, SubmissionApprovalConst.MINUTES_KIND_NAMES[minutes.Kind], registration.Code),
                null, new { MinutesId = minutes.Id, Signatures = verify.Reports.Count, verify.Sha256 });
            _khoDbContext.SaveChanges();
            if (oldKey != null)
            {
                await _fileStorageExternal.DeleteAsync(oldKey);
            }
        }

        // Trạng thái ZIP hồ sơ không đạt của đăng ký đã duyệt (cơ quan nộp của đăng ký hoặc người có quyền phê duyệt, tiếp nhận)
        public ViewReturnZipDto FindReturnZip(int registrationId)
        {
            _logger.LogInformation($"{nameof(FindReturnZip)} registrationId={registrationId}");
            var registration = GetAccessibleRegistration(registrationId);
            var results = _receiveService.FindDossierResults(registration.Id);
            var view = BuildReturnZipView(registration, results.Count(r => r.Result == SubmissionConst.REVIEW_RESULT_FAILED));
            view.PassedDossierCount = results.Count(r => r.Result == SubmissionConst.REVIEW_RESULT_PASSED);
            return view;
        }

        // Tạo ZIP hồ sơ không đạt khi chưa có (lần nén lúc duyệt lỗi hoặc chưa chạy); đã có / đang nén thì trả trạng thái hiện tại
        public ViewReturnZipDto RequestReturnZip(int registrationId)
        {
            _logger.LogInformation($"{nameof(RequestReturnZip)} registrationId={registrationId}, userId={getCurrentUserId()}");
            var registration = GetAccessibleRegistration(registrationId);
            var failedCount = CountFailedDossiers(registration.Id);
            if (failedCount == 0)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNoFailedDossier);
            }
            var view = BuildReturnZipView(registration, failedCount);
            if (view.Status is SubmissionApprovalConst.RETURN_STATUS_NONE or SubmissionApprovalConst.RETURN_STATUS_FAILED)
            {
                EnqueueReturnZip(registration);
                view = BuildReturnZipView(registration, failedCount);
            }
            return view;
        }

        // Nén tệp và đặc tả các hồ sơ không đạt của đăng ký (mỗi hồ sơ một thư mục mã hồ sơ) ra file tạm trên đĩa, đưa lên kho file rồi ghi ReturnObjectKey
        public async Task<object?> BuildReturnZipFromJob(SubmissionReturnZipParametersDto parameters, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(BuildReturnZipFromJob)} registrationId={parameters.RegistrationId}, objectKey={parameters.ObjectKey}");
            var failedIds = _receiveService.FindDossierResults(parameters.RegistrationId)
                .Where(r => r.Result == SubmissionConst.REVIEW_RESULT_FAILED).Select(r => r.Id).ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.AsNoTracking().Where(d => failedIds.Contains(d.Id))
                .OrderBy(d => d.FileCode).ThenBy(d => d.Id).ToList();
            var documents = _khoDbContext.ArchiveDocuments.AsNoTracking().Where(x => failedIds.Contains(x.DossierId))
                .OrderBy(x => x.OrderNo).ThenBy(x => x.Id).Select(x => new { x.Id, x.DossierId, x.DocId, x.FileName, x.ObjectKey }).ToList()
                .ToLookup(x => x.DossierId);
            var configs = dossiers.Select(d => ArchiveConst.KIND_SIP_PACKAGE_TYPES[d.Kind]).Distinct()
                .ToDictionary(t => t, t => _packageConfigService.GetVerifyConfig(t, [PackageSchemaConst.METADATA_PACKAGE, PackageSchemaConst.METADATA_TEXT]));
            var total = Math.Max(1, documents.Sum(g => g.Count()));
            var done = 0;

            await using var zipStream = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, SubmissionApprovalConst.RETURN_ZIP_BUFFER_BYTES,
                FileOptions.DeleteOnClose | FileOptions.Asynchronous);
            using (var archive = new System.IO.Compression.ZipArchive(zipStream, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
            {
                var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var dossier in dossiers)
                {
                    var folder = UniqueName(folders, SafeEntryName(dossier.FileCode), dossier.Id);
                    var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var config = configs[ArchiveConst.KIND_SIP_PACKAGE_TYPES[dossier.Kind]];
                    var packageSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_PACKAGE);
                    var textSchema = config.Schemas.First(s => s.MetadataType == PackageSchemaConst.METADATA_TEXT);
                    var dossierValues = _packageConfigService.BuildDossierElementValues(dossier);
                    dossierValues[ArchiveConst.ELEMENT_FILE_CODE] = dossier.FileCode;
                    var documentIds = documents[dossier.Id].Select(x => x.Id).ToList();
                    var documentValues = (from v in _khoDbContext.ArchiveDocumentDatas
                                          join f in _khoDbContext.DocumentFields.IgnoreQueryFilters() on v.FieldId equals f.Id
                                          where documentIds.Contains(v.DocumentId) && f.Source == DocumentTypeConst.SOURCE_TT05
                                          select new { v.DocumentId, f.Code, v.Value })
                                         .AsEnumerable()
                                         .GroupBy(v => v.DocumentId)
                                         .ToDictionary(g => g.Key, g => g.GroupBy(v => v.Code).ToDictionary(c => c.Key, c => c.First().Value));
                    // Đặc tả đặt tên như trong gói nộp: EAD.xml của hồ sơ, EAD_DOC_<docId>.xml của từng văn bản
                    var specifications = new List<(string FileName, PackageVerifySchema Schema, Dictionary<string, string> Values)>
                    {
                        (ArchiveConst.EAD_FILE_NAME, packageSchema, dossierValues),
                    };
                    specifications.AddRange(documents[dossier.Id].Select(x => (String.Format(SubmissionApprovalConst.RETURN_EAD_DOC_NAME_FORMAT, textSchema.MetadataFilePrefix, x.DocId),
                        textSchema, documentValues.GetValueOrDefault(x.Id) ?? [])));
                    foreach (var specification in specifications)
                    {
                        var content = _packageArchiveExternal.BuildEad(specification.Schema.Fields
                            .Select(f => new PackageArchiveElementDto { ElementName = f.ElementName, Value = specification.Values.GetValueOrDefault(f.ElementName, String.Empty) })
                            .ToList());
                        var specificationName = UniqueName(names, SafeEntryName(specification.FileName), names.Count);
                        await using var specificationStream = archive.CreateEntry(String.Format(SubmissionApprovalConst.RETURN_ENTRY_FORMAT, folder, specificationName)).Open();
                        await specificationStream.WriteAsync(content);
                    }
                    foreach (var document in documents[dossier.Id])
                    {
                        var name = UniqueName(names, SafeEntryName(document.FileName), ++done);
                        // PDF đã nén sẵn nên không nén thêm cho nhanh
                        var entry = archive.CreateEntry(String.Format(SubmissionApprovalConst.RETURN_ENTRY_FORMAT, folder, name),
                            System.IO.Compression.CompressionLevel.NoCompression);
                        await using (var entryStream = entry.Open())
                        {
                            await _fileStorageExternal.DownloadToAsync(document.ObjectKey, entryStream);
                        }
                        await progress.ReportAsync(done * 100 / total, null);
                    }
                }
            }
            var totalSize = zipStream.Length;
            zipStream.Position = 0;
            await _fileStorageExternal.UploadPrivateAsync(zipStream, parameters.ObjectKey, SubmissionApprovalConst.RETURN_ZIP_CONTENT_TYPE);
            _khoDbContext.SubmissionRegistrations.Where(r => r.Id == parameters.RegistrationId)
                .ExecuteUpdate(u => u.SetProperty(r => r.ReturnObjectKey, parameters.ObjectKey));
            return new SubmissionReturnZipResultDto { ObjectKey = parameters.ObjectKey, DossierCount = dossiers.Count, DocumentCount = done, TotalSize = totalSize };
        }

        private void EnqueueReturnZip(SubmissionRegistration registration)
        {
            var parameters = new SubmissionReturnZipParametersDto
            {
                RegistrationId = registration.Id,
                FileName = String.Format(SubmissionApprovalConst.RETURN_FILE_NAME_FORMAT, registration.Code ?? registration.Id.ToString(CultureInfo.InvariantCulture)),
                ObjectKey = String.Format(SubmissionApprovalConst.RETURN_OBJECT_KEY_FORMAT, registration.Id, Guid.NewGuid().ToString("N")),
            };
            _backgroundTaskService.Enqueue(BackgroundTaskConst.KIND_SUBMISSION_RETURN_ZIP, SubmissionConst.REF_TYPE_REGISTRATION,
                registration.Id.ToString(CultureInfo.InvariantCulture), Guid.NewGuid(), parameters,
                String.Format(SubmissionApprovalConst.RETURN_EXCLUSIVE_KEY_FORMAT, registration.Id));
        }

        // ReturnObjectKey có thì Sẵn sàng tải; chưa có thì theo tác vụ nén gần nhất của đăng ký
        private ViewReturnZipDto BuildReturnZipView(SubmissionRegistration registration, int failedCount)
        {
            var view = new ViewReturnZipDto { FailedDossierCount = failedCount };
            var refId = registration.Id.ToString(CultureInfo.InvariantCulture);
            var task = _khoDbContext.BackgroundTasks.AsNoTracking()
                .Where(t => t.Kind == BackgroundTaskConst.KIND_SUBMISSION_RETURN_ZIP && t.RefType == SubmissionConst.REF_TYPE_REGISTRATION && t.RefId == refId)
                .OrderByDescending(t => t.Id).FirstOrDefault();
            var fileName = task != null ? JsonSerializer.Deserialize<SubmissionReturnZipParametersDto>(task.ParametersJson)!.FileName
                : String.Format(SubmissionApprovalConst.RETURN_FILE_NAME_FORMAT, registration.Code ?? refId);
            view.BackgroundTaskId = task?.Id;
            view.FileName = fileName;
            if (registration.ReturnObjectKey != null)
            {
                view.Status = SubmissionApprovalConst.RETURN_STATUS_READY;
                view.TotalSize = task?.ResultJson == null ? null : JsonSerializer.Deserialize<SubmissionReturnZipResultDto>(task.ResultJson)!.TotalSize;
                view.DownloadUrl = _fileStorageExternal.GetTemporaryUrl(registration.ReturnObjectKey, fileName,
                    TimeSpan.FromMinutes(ArchiveConst.FILE_URL_LIFETIME_MINUTES), true);
            }
            else
            {
                view.Status = task?.Status switch
                {
                    null => SubmissionApprovalConst.RETURN_STATUS_NONE,
                    BackgroundTaskConst.STATUS_WAITING => SubmissionApprovalConst.RETURN_STATUS_WAITING,
                    BackgroundTaskConst.STATUS_RUNNING => SubmissionApprovalConst.RETURN_STATUS_RUNNING,
                    // Tác vụ Thành công mà chưa có ReturnObjectKey (ghi lỗi giữa chừng): coi như Lỗi để tạo lại
                    _ => SubmissionApprovalConst.RETURN_STATUS_FAILED,
                };
                view.Progress = task?.Progress;
                view.ErrorMessage = view.Status == SubmissionApprovalConst.RETURN_STATUS_FAILED ? task!.ErrorMessage ?? SubmissionApprovalConst.RETURN_FAILED_MESSAGE : null;
            }
            view.StatusName = SubmissionApprovalConst.RETURN_STATUS_NAMES[view.Status];
            return view;
        }

        private int CountFailedDossiers(int registrationId) =>
            _receiveService.FindDossierResults(registrationId).Count(r => r.Result == SubmissionConst.REVIEW_RESULT_FAILED);

        private SubmissionRegistration GetAccessibleRegistration(int registrationId)
        {
            var registration = GetApprovedRegistration(registrationId);
            if (!CanAccess(registration))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            }
            return registration;
        }

        // Tên trong ZIP bỏ ký tự đường dẫn / điều khiển
        internal static string SafeEntryName(string name)
        {
            var safe = new string(name.Select(c => c is '/' or '\\' || char.IsControl(c) ? SubmissionApprovalConst.RETURN_EMPTY_NAME[0] : c).ToArray()).Trim();
            return safe.Length == 0 ? SubmissionApprovalConst.RETURN_EMPTY_NAME : safe;
        }

        internal static string UniqueName(HashSet<string> used, string name, int discriminator)
        {
            if (used.Add(name))
            {
                return name;
            }
            var unique = String.Format(SubmissionApprovalConst.RETURN_DUPLICATE_NAME_FORMAT, Path.GetFileNameWithoutExtension(name), discriminator, Path.GetExtension(name));
            used.Add(unique);
            return unique;
        }

        // Văn bản người hiện tại được xem: cơ quan nộp của đăng ký (chỉ văn bản lưu trữ đã ký) hoặc người có quyền phê duyệt
        private (SubmissionMinutes Minutes, SubmissionRegistration Registration, bool IsAgency) GetAccessibleMinutes(int minutesId)
        {
            var minutes = _khoDbContext.SubmissionMinutes.FirstOrDefault(m => m.Id == minutesId)
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotFound);
            var registration = GetApprovedRegistration(minutes.RegistrationId);
            var isAgency = FindCurrentAgencyId() != null;
            if (!CanAccess(registration) || (isAgency && minutes.Status == SubmissionApprovalConst.MINUTES_STATUS_DRAFT))
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorMinutesNotFound);
            }
            return (minutes, registration, isAgency);
        }

        private bool CanAccess(SubmissionRegistration registration)
        {
            var agencyId = FindCurrentAgencyId();
            return agencyId != null ? agencyId == registration.AgencyId
                : _permissionService.HasAnyPermission(getCurrentUserId(), [PermissionConstants.FUNCTION_SUBMISSION_APPROVE, PermissionConstants.FUNCTION_SUBMISSION_RECEIVE]);
        }

        private int? FindCurrentAgencyId()
        {
            var currentUserId = getCurrentUserId();
            return _khoDbContext.AgencyUsers.Where(au => au.UserId == currentUserId).Select(au => (int?)au.AgencyId).FirstOrDefault();
        }

        internal static string MinutesFileName(int kind, SubmissionRegistration registration, string suffix = "") =>
            String.Format(SubmissionApprovalConst.MINUTES_FILE_NAME_FORMAT, SubmissionApprovalConst.MINUTES_FILE_PREFIXES[kind],
                (registration.Code ?? registration.Id.ToString(CultureInfo.InvariantCulture)) + suffix);

        // Văn bản của đăng ký: Biên bản nhận gói còn Nháp không áp dụng khi nộp trực tuyến hoặc bước nộp đã lập (TT05 Đ22.2đ); đã ký thì vẫn giữ
        public IQueryable<SubmissionMinutes> FindApplicableMinutesQuery(SubmissionRegistration registration)
        {
            var needHandover = registration.SubmitMethod == SubmissionConst.SUBMIT_METHOD_DIRECT && String.IsNullOrEmpty(registration.HandoverJson);
            return _khoDbContext.SubmissionMinutes.Where(m => m.RegistrationId == registration.Id
                && (needHandover || m.Kind != SubmissionApprovalConst.MINUTES_KIND_HANDOVER_PACKAGE || m.Status != SubmissionApprovalConst.MINUTES_STATUS_DRAFT));
        }

        private ViewMinutesDto ToView(SubmissionMinutes minutes, SubmissionMinutesContextDto context)
        {
            var saved = ReadInput(minutes);
            return new ViewMinutesDto
            {
                Id = minutes.Id,
                Kind = minutes.Kind,
                KindName = SubmissionApprovalConst.MINUTES_KIND_NAMES[minutes.Kind],
                Status = minutes.Status,
                StatusName = SubmissionApprovalConst.MINUTES_STATUS_NAMES.GetValueOrDefault(minutes.Status, String.Empty),
                HasFile = minutes.ObjectKey != null,
                HasSignedFile = minutes.SignedObjectKey != null,
                HasAgencySignedFile = minutes.SignedByAgencyObjectKey != null,
                NeedAgencySign = SubmissionApprovalConst.AGENCY_SIGN_KINDS.Contains(minutes.Kind),
                SigningBatchId = minutes.SigningBatchId,
                ModifiedDate = minutes.ModifiedDate ?? minutes.CreatedDate,
                Fields = SubmissionApprovalConst.MINUTES_INPUT_FIELDS[minutes.Kind].Select(f => new MinutesInputFieldDto
                {
                    Key = f.Key,
                    Label = f.Label,
                    Required = f.Required,
                    IsSaved = saved.ContainsKey(f.Key),
                    Value = FieldValue(minutes, f.Key, context),
                }).ToList(),
            };
        }

        private static Dictionary<string, string> ReadInput(SubmissionMinutes minutes) =>
            String.IsNullOrEmpty(minutes.InputJson) ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(minutes.InputJson) ?? [];

        // Giá trị một ô nhập: đã lưu thì lấy giá trị lưu (kể cả khi đã xoá trắng: không lưu khoá), chưa lưu lần nào thì giá trị gợi ý
        private static string? FieldValue(SubmissionMinutes minutes, string key, SubmissionMinutesContextDto context)
        {
            if (!String.IsNullOrEmpty(minutes.InputJson))
            {
                return ReadInput(minutes).GetValueOrDefault(key);
            }
            return context.Defaults.GetValueOrDefault(minutes.Kind)?.GetValueOrDefault(key);
        }

        private static List<string[]> FailedRows(SubmissionMinutesContextDto context) =>
            context.Failed.Select((d, i) => new[] { (i + 1).ToString(CultureInfo.InvariantCulture), d.FileCode, d.Title, d.FailedReason ?? String.Empty }).ToList();

        // Bảng rỗng in một dòng "Không có"
        private static List<string[]> OrEmpty(List<string[]> rows, int columnCount)
        {
            if (rows.Count > 0)
            {
                return rows;
            }
            var row = Enumerable.Repeat(String.Empty, columnCount).ToArray();
            row[1] = SubmissionApprovalConst.APPENDIX_EMPTY;
            return [row];
        }

        private static string Count(int dossiers, int documents) =>
            String.Format(CultureInfo.InvariantCulture, SubmissionApprovalConst.COUNT_FORMAT, dossiers, documents);

        private SubmissionMinutesContextDto BuildMinutesContext(SubmissionRegistration registration)
        {
            var agency = _khoDbContext.Agencies.IgnoreQueryFilters().Where(a => a.Id == registration.AgencyId).Select(a => new { a.Code, a.Name }).First();
            var results = _receiveService.FindDossierResults(registration.Id);
            var ids = results.Select(d => d.Id).ToList();
            var dossiers = _khoDbContext.ArchiveDossiers.Where(d => ids.Contains(d.Id))
                .Select(d => new { d.Id, d.StartDate, d.EndDate, d.NumberOfPage }).ToList();
            var report = String.IsNullOrEmpty(registration.ReportJson) ? null : JsonSerializer.Deserialize<SaveProcessReportDto>(registration.ReportJson);
            var handover = String.IsNullOrEmpty(registration.HandoverJson) ? null : JsonSerializer.Deserialize<SaveHandoverDto>(registration.HandoverJson);
            var context = new SubmissionMinutesContextDto
            {
                Registration = registration,
                AgencyCode = agency.Code,
                AgencyName = agency.Name,
                Passed = results.Where(d => d.Result == SubmissionConst.REVIEW_RESULT_PASSED).ToList(),
                Failed = results.Where(d => d.Result == SubmissionConst.REVIEW_RESULT_FAILED).ToList(),
                CatalogCount = _khoDbContext.SubmissionCatalogItems.Count(i => i.RegistrationId == registration.Id),
                DecisionNoText = LongNo(registration.DecisionNo, registration.DecisionDate),
                Years = dossiers.ToDictionary(d => d.Id, d => (d.StartDate, d.EndDate)),
                Pages = dossiers.ToDictionary(d => d.Id, d => d.NumberOfPage),
                Sizes = _khoDbContext.ArchiveDocuments.Where(x => ids.Contains(x.DossierId))
                    .GroupBy(x => x.DossierId).Select(g => new { g.Key, Size = g.Sum(x => x.FileSize) }).ToDictionary(g => g.Key, g => g.Size),
            };
            var placeName = report?.PlaceName;
            var passedYears = context.Passed.SelectMany(d => new[] { context.Years.GetValueOrDefault(d.Id).Start, context.Years.GetValueOrDefault(d.Id).End })
                .Where(d => d != null).Select(d => d!.Value.Year).ToList();
            context.Defaults = new Dictionary<int, Dictionary<string, string?>>
            {
                [SubmissionApprovalConst.MINUTES_KIND_DECISION] = new()
                {
                    [FormTemplateConst.FIELD_DIA_DANH] = placeName,
                    ["SoBaoCao"] = LongNo(report?.SymbolNo, registration.SubmittedForApprovalDate),
                },
                [SubmissionApprovalConst.MINUTES_KIND_SUBMISSION] = new() { [FormTemplateConst.FIELD_DIA_DANH] = placeName },
                // Đăng ký nộp trực tiếp đã lập biên bản nhận gói ở bước nộp: lấy phần đã nhập làm gợi ý
                [SubmissionApprovalConst.MINUTES_KIND_HANDOVER_PACKAGE] = new()
                {
                    [FormTemplateConst.FIELD_SO_KY_HIEU] = handover?.SymbolNo,
                    [FormTemplateConst.FIELD_DIA_DANH] = handover?.PlaceName ?? placeName,
                    ["TongSoThietBi"] = handover?.DeviceCount?.ToString(CultureInfo.InvariantCulture),
                    ["MoTaThietBi"] = handover?.DeviceDescription,
                    ["ThoiGianGiaoNhan"] = handover?.HandoverTime?.ToString(SubmissionConst.HANDOVER_TIME_FORMAT, CultureInfo.InvariantCulture),
                    ["NguoiGiao"] = handover?.DeliveredBy,
                    ["NguoiNhan"] = handover?.ReceivedBy,
                    ["GhiChu"] = handover?.Note,
                },
                [SubmissionApprovalConst.MINUTES_KIND_DELIVERY] = new()
                {
                    [FormTemplateConst.FIELD_DIA_DANH] = placeName,
                    ["TenPhong"] = registration.FondsId == null ? null
                        : _khoDbContext.Fonds.IgnoreQueryFilters().Where(f => f.Id == registration.FondsId).Select(f => f.Name).FirstOrDefault(),
                    ["ThoiGianTaiLieu"] = passedYears.Count == 0 ? null
                        : String.Format(CultureInfo.InvariantCulture, SubmissionApprovalConst.YEAR_RANGE_FORMAT, passedYears.Min(), passedYears.Max()),
                },
                [SubmissionApprovalConst.MINUTES_KIND_RETURN] = new() { [FormTemplateConst.FIELD_DIA_DANH] = placeName },
            };
            return context;
        }

        // "<số> ngày dd tháng MM năm yyyy"; thiếu số thì null
        private static string? LongNo(string? no, DateTime? date)
        {
            if (no == null)
            {
                return null;
            }
            return date == null ? no
                : String.Format(SubmissionApprovalConst.DOCUMENT_NO_FORMAT, no, date.Value.ToString(SubmissionApprovalConst.LONG_DATE_FORMAT, CultureInfo.InvariantCulture));
        }

        private SubmissionRegistration GetApprovedRegistration(int registrationId)
        {
            var registration = _khoDbContext.SubmissionRegistrations.FirstOrDefault(r => r.Id == registrationId && SubmissionConst.RECEIVE_STATUSES.Contains(r.Status))
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_COMPLETED)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNotApproved);
            }
            return registration;
        }

        private void AddHistory(int registrationId, int? fromStatus, int toStatus, string? note, string userId, DateTime now)
        {
            _khoDbContext.SubmissionStatusHistories.Add(new SubmissionStatusHistory
            {
                RefType = SubmissionConst.REF_TYPE_REGISTRATION,
                RefId = registrationId,
                FromStatus = fromStatus,
                ToStatus = toStatus,
                Note = note,
                CreatedBy = userId,
                CreatedDate = now,
            });
        }

        // Khoá dòng đăng ký (gọi trong transaction); phải đang Đã trình
        private SubmissionRegistration LockProposedRegistration(int registrationId)
        {
            var registration = _khoDbContext.SubmissionRegistrations
                .FromSqlInterpolated($"SELECT * FROM [thunop].[SubmissionRegistration] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {registrationId}")
                .FirstOrDefault(r => SubmissionConst.RECEIVE_STATUSES.Contains(r.Status))
                ?? throw new UserFriendlyException(ErrorCodes.SubmissionErrorRegistrationNotFound);
            if (registration.Status != SubmissionConst.REGISTRATION_STATUS_PROPOSED)
            {
                throw new UserFriendlyException(ErrorCodes.SubmissionErrorNotProposed);
            }
            return registration;
        }
    }
}
