using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Usage.Dtos.Tracking;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.domain.Module.Usage.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Constants.Usage;
using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Usage.Implements
{
    // Bảng theo dõi hạn chung (NĐ 113 Đ19.1): hạn lấy từ cột hạn sẵn có của từng bảng gốc, chỉ đọc bảng gốc
    public class TrackingService : BaseService, ITrackingService
    {
        private static readonly int[] RegistrationTypes = [TrackingConst.TYPE_REGISTRATION_CONFIRM, TrackingConst.TYPE_REGISTRATION_APPROVE];
        private static readonly int[] RequestTypes = [TrackingConst.TYPE_REQUEST_READ, TrackingConst.TYPE_REQUEST_COPY, TrackingConst.TYPE_REQUEST_INFO];

        private readonly IPermissionService _permissionService;
        private readonly IWorkingDayService _workingDayService;
        private readonly INotificationService _notificationService;

        public TrackingService(KhoDbContext khoDbContext, IMapper mapper, ILogger<TrackingService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService, IWorkingDayService workingDayService, INotificationService notificationService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
            _workingDayService = workingDayService;
            _notificationService = notificationService;
        }

        // Người xem chỉ thấy loại việc mà mình có quyền xem màn gốc; quá hạn lên đầu rồi gần hạn
        public PagingResult<GetListTrackingDto> FindPaging(FindPagingTrackingDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)} dto={JsonSerializer.Serialize(dto)}");
            if (dto.Type != null && !TrackingConst.TYPE_NAMES.ContainsKey(dto.Type.Value))
            {
                throw new UserFriendlyException(ErrorCodes.TrackingErrorTypeInvalid);
            }
            if (dto.DueState != null && !TrackingConst.DUE_STATES.Contains(dto.DueState.Value))
            {
                throw new UserFriendlyException(ErrorCodes.TrackingErrorDueStateInvalid);
            }
            if (dto.FromDate != null && dto.ToDate != null && dto.FromDate.Value.Date > dto.ToDate.Value.Date)
            {
                throw new UserFriendlyException(ErrorCodes.TrackingErrorDateRangeInvalid);
            }
            var userId = getCurrentUserId();
            var types = new List<int>();
            if (_permissionService.HasAnyPermission(userId, [PermissionConstants.FUNCTION_REGISTRATION_VIEW]))
            {
                types.AddRange(RegistrationTypes);
            }
            if (_permissionService.HasAnyPermission(userId, [PermissionConstants.FUNCTION_READER_VIEW, PermissionConstants.FUNCTION_READER_APPROVE]))
            {
                types.Add(TrackingConst.TYPE_READER);
            }
            if (_permissionService.HasAnyPermission(userId,
                [PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW, PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE, PermissionConstants.FUNCTION_INFO_APPROVE]))
            {
                types.AddRange(RequestTypes);
            }
            if (dto.Type != null)
            {
                types = types.Where(t => t == dto.Type).ToList();
            }
            if (types.Count == 0)
            {
                return new PagingResult<GetListTrackingDto> { Items = [], TotalItems = 0 };
            }

            var today = GetVietnamTime().Date;
            var tomorrow = today.AddDays(1);
            var fromDate = dto.FromDate?.Date;
            var toDate = dto.ToDate?.Date.AddDays(1);
            var query = FindPendingQuery(types)
                .Where(x => (dto.Status == null || x.Status == dto.Status)
                    && (dto.DueState == null
                        || (dto.DueState == TrackingConst.DUE_STATE_OVERDUE && x.Deadline < today)
                        || (dto.DueState == TrackingConst.DUE_STATE_TODAY && x.Deadline >= today && x.Deadline < tomorrow)
                        || (dto.DueState == TrackingConst.DUE_STATE_OVERDUE_OR_TODAY && x.Deadline < tomorrow)
                        || (dto.DueState == TrackingConst.DUE_STATE_IN_TIME && x.Deadline >= tomorrow))
                    && (fromDate == null || x.SubmittedDate >= fromDate)
                    && (toDate == null || x.SubmittedDate < toDate)
                    && (String.IsNullOrEmpty(dto.Keyword) || (x.Code != null && x.Code.Contains(dto.Keyword))
                        || (x.SenderName != null && x.SenderName.Contains(dto.Keyword))))
                .OrderBy(x => x.Deadline).ThenBy(x => x.Type).ThenBy(x => x.RefId);
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.TypeName = TrackingConst.TYPE_NAMES.GetValueOrDefault(item.Type, String.Empty);
                item.StatusName = (RegistrationTypes.Contains(item.Type) ? SubmissionConst.REGISTRATION_STATUS_NAMES
                    : item.Type == TrackingConst.TYPE_READER ? ReaderConst.STATUS_NAMES : UsageRequestConst.STATUS_NAMES)
                    .GetValueOrDefault(item.Status, String.Empty);
                item.StepName = TrackingConst.STEP_NAMES.GetValueOrDefault(item.Step, String.Empty);
                var deadline = item.Deadline.Date;
                if (deadline == today)
                {
                    item.DueState = TrackingConst.DUE_STATE_TODAY;
                    item.RemainingDays = 0;
                }
                else if (deadline < today)
                {
                    // Hạn rơi vào ngày nghỉ sát hôm nay thì vẫn tính quá ít nhất một ngày
                    item.DueState = TrackingConst.DUE_STATE_OVERDUE;
                    item.RemainingDays = -Math.Max(1, _workingDayService.CountWorkingDays(deadline.AddDays(1), today));
                }
                else
                {
                    item.DueState = TrackingConst.DUE_STATE_IN_TIME;
                    item.RemainingDays = Math.Max(1, _workingDayService.CountWorkingDays(today.AddDays(1), deadline));
                }
            }
            return new PagingResult<GetListTrackingDto> { Items = items, TotalItems = total };
        }

        // Chạy mỗi sáng, bỏ qua ngày nghỉ: việc hết hạn hôm nay nhắc người xử lý bước đang chờ; việc đã quá hạn nhắc người xử lý và
        // Lãnh đạo lưu trữ. Mỗi việc mỗi mốc chỉ nhắc một lần
        public async Task<TrackingRemindResultDto> RemindDue()
        {
            var now = GetVietnamTime();
            var today = now.Date;
            var result = new TrackingRemindResultDto();
            if (!_workingDayService.IsWorkingDay(today))
            {
                _logger.LogInformation($"{nameof(RemindDue)} skip non-working day {today:yyyy-MM-dd}");
                return result;
            }
            var tomorrow = today.AddDays(1);
            var items = FindPendingQuery(TrackingConst.TYPE_NAMES.Keys.ToList()).Where(x => x.Deadline < tomorrow).ToList();
            var refIds = items.Select(i => i.RefId).Distinct().ToList();
            var sent = _khoDbContext.TrackingReminders.Where(t => refIds.Contains(t.RefId))
                .Select(t => new { t.RefType, t.RefId, t.Milestone })
                .AsEnumerable()
                .Select(t => (t.RefType, t.RefId, t.Milestone))
                .ToHashSet();
            var usersByPermission = new Dictionary<string, List<string>>();
            List<string>? leaderUserIds = null;
            foreach (var item in items)
            {
                var milestone = item.Deadline < today ? TrackingConst.MILESTONE_OVERDUE : TrackingConst.MILESTONE_DUE;
                if (sent.Contains((item.Type, item.RefId, milestone)))
                {
                    continue;
                }
                var permissionKey = item.Type switch
                {
                    TrackingConst.TYPE_REGISTRATION_CONFIRM => PermissionConstants.FUNCTION_REGISTRATION_REVIEW,
                    TrackingConst.TYPE_REGISTRATION_APPROVE => PermissionConstants.FUNCTION_SUBMISSION_APPROVE,
                    TrackingConst.TYPE_READER => PermissionConstants.FUNCTION_READER_APPROVE,
                    _ => item.Step switch
                    {
                        TrackingConst.STEP_STATE => PermissionConstants.FUNCTION_USAGE_REQUEST_STATE_APPROVE,
                        TrackingConst.STEP_LEADER => PermissionConstants.FUNCTION_USAGE_REQUEST_APPROVE,
                        _ => PermissionConstants.FUNCTION_USAGE_REQUEST_REVIEW,
                    },
                };
                if (!usersByPermission.TryGetValue(permissionKey, out var userIds))
                {
                    userIds = _permissionService.FindUserIdsWithPermission(permissionKey);
                    usersByPermission[permissionKey] = userIds;
                }
                var recipients = userIds;
                if (milestone == TrackingConst.MILESTONE_OVERDUE)
                {
                    leaderUserIds ??= (from ur in _khoDbContext.UserRoles
                                       join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                                       join u in _khoDbContext.Users on ur.UserId equals u.Id
                                       where r.Name == RoleConstants.ROLE_ARCHIVE_LEADER && !u.Deleted
                                       select ur.UserId).Distinct().ToList();
                    recipients = userIds.Union(leaderUserIds).ToList();
                }
                // Lưu trước khi báo: tiến trình tắt giữa chừng thì lần chạy sau không báo lại
                _khoDbContext.TrackingReminders.Add(new TrackingReminder { RefType = item.Type, RefId = item.RefId, Milestone = milestone, SentDate = now });
                _khoDbContext.SaveChanges();
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = milestone == TrackingConst.MILESTONE_OVERDUE ? NotificationConst.TYPE_TRACKING_OVERDUE : NotificationConst.TYPE_TRACKING_DUE,
                    RefType = RegistrationTypes.Contains(item.Type) ? TrackingConst.REF_TYPE_REGISTRATION
                        : item.Type == TrackingConst.TYPE_READER ? TrackingConst.REF_TYPE_READER : TrackingConst.REF_TYPE_REQUEST,
                    RefId = item.RefId.ToString(CultureInfo.InvariantCulture),
                    UserIds = recipients,
                    IncludeAdmins = false,
                    SubjectName = String.Format(TrackingConst.REMIND_TEXT_FORMAT, TrackingConst.TYPE_NAMES[item.Type], item.Code ?? item.SenderName,
                        item.Deadline.ToString(TrackingConst.DATE_FORMAT, CultureInfo.InvariantCulture)),
                });
                result.ItemCount++;
                result.NotifiedUserCount += recipients.Count;
            }
            _logger.LogInformation($"{nameof(RemindDue)} items={result.ItemCount}, users={result.NotifiedUserCount}");
            return result;
        }

        // Gộp các nguồn ở SQL để phân trang ở DB. Đăng ký nộp Đã trình lấy hạn phê duyệt tính từ lúc tiếp nhận;
        // phiếu chỉ tính khi còn Chờ xét / Đang xét vì hạn của phiếu là hạn xét
        private IQueryable<GetListTrackingDto> FindPendingQuery(IReadOnlyCollection<int> types)
        {
            var queries = new List<IQueryable<GetListTrackingDto>>();
            if (types.Contains(TrackingConst.TYPE_REGISTRATION_CONFIRM))
            {
                queries.Add(from r in _khoDbContext.SubmissionRegistrations
                            join a in _khoDbContext.Agencies on r.AgencyId equals a.Id into agencies
                            from a in agencies.DefaultIfEmpty()
                            where r.Status == SubmissionConst.REGISTRATION_STATUS_WAITING_CONFIRM && r.ResponseDeadline != null
                            select new GetListTrackingDto
                            {
                                Type = TrackingConst.TYPE_REGISTRATION_CONFIRM,
                                RefId = r.Id,
                                Code = r.Code,
                                SenderName = a != null ? a.Name : null,
                                Organization = null,
                                Status = r.Status,
                                Step = TrackingConst.STEP_OFFICER,
                                SubmittedDate = r.FirstSubmittedDate,
                                Deadline = r.ResponseDeadline!.Value,
                            });
            }
            if (types.Contains(TrackingConst.TYPE_REGISTRATION_APPROVE))
            {
                queries.Add(from r in _khoDbContext.SubmissionRegistrations
                            join a in _khoDbContext.Agencies on r.AgencyId equals a.Id into agencies
                            from a in agencies.DefaultIfEmpty()
                            where r.Status == SubmissionConst.REGISTRATION_STATUS_PROPOSED && r.ApprovalDeadline != null
                            select new GetListTrackingDto
                            {
                                Type = TrackingConst.TYPE_REGISTRATION_APPROVE,
                                RefId = r.Id,
                                Code = r.Code,
                                SenderName = a != null ? a.Name : null,
                                Organization = null,
                                Status = r.Status,
                                Step = TrackingConst.STEP_LEADER,
                                SubmittedDate = r.SubmittedForApprovalDate,
                                Deadline = r.ApprovalDeadline!.Value,
                            });
            }
            if (types.Contains(TrackingConst.TYPE_READER))
            {
                queries.Add(from r in _khoDbContext.Readers
                            where r.Status == ReaderConst.STATUS_PENDING
                            select new GetListTrackingDto
                            {
                                Type = TrackingConst.TYPE_READER,
                                RefId = r.Id,
                                Code = null,
                                SenderName = r.FullName,
                                Organization = r.Organization,
                                Status = r.Status,
                                Step = TrackingConst.STEP_OFFICER,
                                SubmittedDate = r.CreatedDate,
                                Deadline = r.Deadline,
                            });
            }
            var requestKinds = new List<int>();
            if (types.Contains(TrackingConst.TYPE_REQUEST_READ))
            {
                requestKinds.Add(UsageRequestConst.KIND_READ);
            }
            if (types.Contains(TrackingConst.TYPE_REQUEST_COPY))
            {
                requestKinds.Add(UsageRequestConst.KIND_COPY);
            }
            if (types.Contains(TrackingConst.TYPE_REQUEST_INFO))
            {
                requestKinds.Add(UsageRequestConst.KIND_INFO);
            }
            if (requestKinds.Count > 0)
            {
                // Bước đang chờ: còn đợt trình chưa duyệt thì Lãnh đạo, còn dòng trình QLNN thì QLNN, còn lại viên chức xét
                queries.Add(from r in _khoDbContext.UsageRequests
                            join u in _khoDbContext.Users on r.ReaderUserId equals u.Id into users
                            from u in users.DefaultIfEmpty()
                            where UsageRequestConst.OPEN_STATUSES.Contains(r.Status) && requestKinds.Contains(r.Kind)
                            select new GetListTrackingDto
                            {
                                Type = r.Kind == UsageRequestConst.KIND_READ ? TrackingConst.TYPE_REQUEST_READ
                                    : r.Kind == UsageRequestConst.KIND_COPY ? TrackingConst.TYPE_REQUEST_COPY : TrackingConst.TYPE_REQUEST_INFO,
                                RefId = r.Id,
                                Code = r.Code,
                                SenderName = u != null ? u.FullName : null,
                                Organization = _khoDbContext.Readers.Where(x => x.UserId == r.ReaderUserId && x.Status == ReaderConst.STATUS_APPROVED)
                                    .Select(x => x.Organization).FirstOrDefault(),
                                Status = r.Status,
                                Step = _khoDbContext.UsageRequestItems.Any(i => i.RequestId == r.Id && i.BatchNo != null && i.ApprovedDate == null)
                                    ? TrackingConst.STEP_LEADER
                                    : _khoDbContext.UsageRequestItems.Any(i => i.RequestId == r.Id && i.Status == UsageRequestConst.ITEM_STATUS_AT_STATE)
                                        ? TrackingConst.STEP_STATE : TrackingConst.STEP_OFFICER,
                                SubmittedDate = r.ReceivedDate,
                                Deadline = r.Deadline,
                            });
            }
            return queries.Skip(1).Aggregate(queries[0], (all, next) => all.Concat(next));
        }
    }
}
