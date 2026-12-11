using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.SignalR;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Construction.DocumentTypes.Repositories;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.SignalR;
using System.Text.Json;

namespace sh.be.applications.Module.Core.Implements
{
    // Ghi thông báo; NotificationService gọi trong scope riêng nên DbContext ở đây tách khỏi DbContext của nghiệp vụ
    public class NotificationWriter : BaseService
    {
        private readonly IUserNotificationRepository _userNotificationRepository;
        private readonly IProjectMemberRepository _projectMemberRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IDocumentTypeRepository _documentTypeRepository;
        private readonly IUserRepository _userRepository;
        private readonly ISignalRExternal _signalRExternal;

        public NotificationWriter(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<NotificationWriter> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IUserNotificationRepository userNotificationRepository, IProjectMemberRepository projectMemberRepository, IRoleRepository roleRepository,
            IProjectRepository projectRepository, IDocumentTypeRepository documentTypeRepository, IUserRepository userRepository, ISignalRExternal signalRExternal
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _userNotificationRepository = userNotificationRepository;
            _projectMemberRepository = projectMemberRepository;
            _roleRepository = roleRepository;
            _projectRepository = projectRepository;
            _documentTypeRepository = documentTypeRepository;
            _userRepository = userRepository;
            _signalRExternal = signalRExternal;
        }

        // Mỗi người nhận một dòng (Type gom được thì cập nhật dòng chưa đọc trong 10 phút), câu theo vai trò, rồi đẩy NotificationCreated
        public async Task WriteAsync(NotifyRequestDto dto)
        {
            var members = dto.ProjectId != null ? await _projectMemberRepository.GetActiveMembersAsync(dto.ProjectId.Value, dto.DocumentTypeId) : [];
            var adminUserIds = (await _roleRepository.GetAdminUserIdsAsync()).ToHashSet();
            var recipientUserIds = ResolveRecipientUserIds(dto, members, adminUserIds);
            if (recipientUserIds.Count == 0)
            {
                return;
            }

            // Chỉ Admin có BackgroundTaskId
            var managerUserIds = ResolveManagerUserIds(dto, members, adminUserIds);

            var project = dto.ProjectId != null ? await _projectRepository.FindByIdAsNoTrackingAsync(dto.ProjectId.Value) : null;
            var documentType = dto.DocumentTypeId != null ? await _documentTypeRepository.FindByIdAsync(dto.DocumentTypeId.Value) : null;
            var actor = dto.ActorUserId != null ? await _userRepository.FindByIdAsync(dto.ActorUserId) : null;
            var text = new NotificationTextDto
            {
                PairName = String.Join(NotificationConst.PAIR_SEPARATOR, new[] { project?.Name, documentType?.Name }.Where(name => !String.IsNullOrEmpty(name))),
                ActorName = actor?.FullName,
                ErrorMessage = dto.ErrorMessage,
                ProjectCounts = dto.ProjectCounts,
                DeadlineType = dto.DeadlineType,
                EndedAt = dto.EndedAt,
                DaysLeft = dto.DaysLeft,
                EntryUserName = dto.EntryUserName,
                DocumentCount = dto.DocumentCount,
                SampleSize = dto.SampleSize,
                FailedCount = dto.FailedCount,
                IsPassed = dto.IsPassed,
                IsNextRound = dto.IsNextRound,
            };

            var now = GetVietnamTime();
            var isGrouped = NotificationConst.GROUPED_TYPES.Contains(dto.Type);
            var notifications = new List<UserNotification>();
            foreach (var userId in recipientUserIds)
            {
                var notification = isGrouped
                    ? await _userNotificationRepository.FindGroupableAsync(userId, dto.Type, dto.ProjectId, dto.DocumentTypeId, now.AddMinutes(-NotificationConst.GROUP_WINDOW_MINUTES))
                    : null;
                var previousPayload = notification?.PayloadJson != null
                    ? JsonSerializer.Deserialize<NotificationPayloadDto>(notification.PayloadJson)!
                    : new NotificationPayloadDto();
                // Chỉ cộng văn bản chưa có trong dòng đang gom; danh sách id bị cắt còn số đếm giữ số thật
                var newSubmissionIds = dto.SubmissionIds.Except(previousPayload.SubmissionIds).ToList();
                var payload = new NotificationPayloadDto
                {
                    SubmissionIds = previousPayload.SubmissionIds.Concat(newSubmissionIds).TakeLast(NotificationConst.PAYLOAD_MAX_SUBMISSIONS).ToList(),
                    TotalCount = previousPayload.TotalCount + newSubmissionIds.Count,
                };
                var payloadJson = payload.TotalCount > 0 ? JsonSerializer.Serialize(payload) : null;

                text.SubmissionCount = payload.TotalCount;
                text.MemberRole = dto.RecipientRole ?? members.FirstOrDefault(m => m.UserId == userId)?.Role;
                var (title, body) = NotificationTextBuilder.Build(dto.Type, managerUserIds.Contains(userId), text);
                if (notification == null)
                {
                    notification = UserNotification.Create(userId, dto.Type, title, body, dto.ProjectId, dto.DocumentTypeId,
                        adminUserIds.Contains(userId) ? dto.BackgroundTaskId : null, payloadJson, now);
                    _userNotificationRepository.Add(notification);
                }
                else
                {
                    notification.Regroup(title, body, payloadJson, now);
                }
                notifications.Add(notification);
            }
            await _unitOfWork.SaveChangesAsync();

            foreach (var notification in notifications)
            {
                await _signalRExternal.SendToUserAsync(notification.UserId, SignalRConst.EVENT_NOTIFICATION_CREATED, new ViewNotificationCreatedDto
                {
                    Id = notification.Id,
                    Type = notification.Type,
                    Title = notification.Title,
                    Body = notification.Body,
                    ProjectId = notification.ProjectId,
                    DocumentTypeId = notification.DocumentTypeId,
                    BackgroundTaskId = notification.BackgroundTaskId,
                    IsPassed = notification.Type == NotificationConst.TYPE_QA_SAMPLE_CONCLUDED ? dto.IsPassed : (bool?)null,
                    CreatedDate = notification.CreatedDate,
                    UnreadCount = await _userNotificationRepository.CountUnreadAsync(notification.UserId),
                });
            }
        }

        // Người nhận: UserIds + thành viên có vai trò trong MemberRoles + mọi Admin khi IncludeAdmins, bỏ người bấm khi ExcludeActor; người tạo là Admin cũng chỉ một dòng
        public static List<string> ResolveRecipientUserIds(NotifyRequestDto dto, IEnumerable<ProjectMember> members, IReadOnlySet<string> adminUserIds)
        {
            return dto.UserIds
                .Concat(members.Where(m => dto.MemberRoles.Contains(m.Role)).Select(m => m.UserId))
                .Concat(dto.IncludeAdmins ? adminUserIds : [])
                .Where(userId => !dto.ExcludeActor || userId != dto.ActorUserId)
                .Distinct()
                .ToList();
        }

        // Người nhận câu quản lý: Admin / SuperAdmin hệ thống, thêm Leader của cặp (hoặc chỉ người bấm khi IsManagerTextActorOnly)
        public static HashSet<string> ResolveManagerUserIds(NotifyRequestDto dto, IEnumerable<ProjectMember> members, IReadOnlySet<string> adminUserIds)
        {
            var managerUserIds = dto.IsManagerTextActorOnly
                ? (dto.ActorUserId != null ? [dto.ActorUserId] : new HashSet<string>())
                : members.Where(m => m.Role == RoleConstants.ROLE_LEADER).Select(m => m.UserId).ToHashSet();
            managerUserIds.UnionWith(adminUserIds);
            return managerUserIds;
        }
    }
}
