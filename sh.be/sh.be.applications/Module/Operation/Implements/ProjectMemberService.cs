using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.applications.Module.Operation.Dtos.ProjectMember;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.applications.Module.Operation.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.domain.Module.Operation.StaffGroups.Repositories;
using sh.be.domain.Module.Operation.StaffGroups.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Operation.Implements
{
    public class ProjectMemberService : BaseService, IProjectMemberService
    {
        private readonly IProjectMemberRepository _projectMemberRepository;
        private readonly IStaffGroupRepository _staffGroupRepository;
        private readonly IUserRepository _userRepository;
        private readonly IProjectMemberQuery _projectMemberQuery;
        private readonly ProjectMemberDomainService _projectMemberDomainService;
        private readonly StaffGroupDomainService _staffGroupDomainService;
        private readonly INotificationService _notificationService;
        private readonly ISubmissionAssignmentService _submissionAssignmentService;

        public ProjectMemberService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<ProjectMemberService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IProjectMemberRepository projectMemberRepository, IStaffGroupRepository staffGroupRepository, IUserRepository userRepository, IProjectMemberQuery projectMemberQuery,
            ProjectMemberDomainService projectMemberDomainService, StaffGroupDomainService staffGroupDomainService, INotificationService notificationService,
            ISubmissionAssignmentService submissionAssignmentService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _projectMemberRepository = projectMemberRepository;
            _staffGroupRepository = staffGroupRepository;
            _userRepository = userRepository;
            _projectMemberQuery = projectMemberQuery;
            _projectMemberDomainService = projectMemberDomainService;
            _staffGroupDomainService = staffGroupDomainService;
            _notificationService = notificationService;
            _submissionAssignmentService = submissionAssignmentService;
        }

        public async Task<BaseResponsePagingDto<ViewProjectMemberDto>> FindPaging(int projectId, FindPagingProjectMemberDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)}, projectId={projectId}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > ProjectMemberConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {ProjectMemberConst.MAX_PAGE_SIZE}");
            }
            if (dto.Role != null && !ProjectMemberConst.ROLES.Contains(dto.Role))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"role phải là {string.Join(", ", ProjectMemberConst.ROLES)}");
            }
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, dto.DocumentTypeId, getCurrentUserId(), false);
            return await _projectMemberQuery.FindPaging(projectId, dto, access.LeaderUserId);
        }

        public async Task<BaseResponsePagingDto<ProjectMemberCandidateDto>> FindCandidates(int projectId, FindProjectMemberCandidateDto dto)
        {
            _logger.LogInformation($"{nameof(FindCandidates)}, projectId={projectId}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > ProjectMemberConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {ProjectMemberConst.MAX_PAGE_SIZE}");
            }
            if (!ProjectMemberConst.ROLES.Contains(dto.Role))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"role phải là {string.Join(", ", ProjectMemberConst.ROLES)}");
            }
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, dto.DocumentTypeId, currentUserId, false);
            if (!access.IsAdmin && dto.Role == RoleConstants.ROLE_LEADER)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorNotProjectLeader);
            }
            if (dto.StaffGroupId.HasValue)
            {
                await _staffGroupDomainService.EnsureAccessibleAsync(dto.StaffGroupId.Value, currentUserId, access.IsAdmin);
            }
            return await _projectMemberQuery.FindCandidates(projectId, dto);
        }

        // Admin thêm Leader cho cặp, bỏ qua người không hợp lệ kèm lý do
        public async Task<AddProjectMemberResultDto> AddLeaders(int projectId, AddProjectLeaderDto dto)
        {
            _logger.LogInformation($"{nameof(AddLeaders)}, projectId={projectId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, dto.DocumentTypeId, currentUserId, true);
            if (!access.IsAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorNotProjectLeader);
            }

            var userIds = dto.UserIds.Distinct().ToList();
            var roleNamesByUser = await _projectMemberRepository.GetUserRoleNamesAsync(userIds);
            var existingMemberUserIds = await _projectMemberRepository.GetMemberUserIdsAsync(projectId, dto.DocumentTypeId);

            var now = GetVietnamTime();
            List<ProjectMember> addedMembers = [];
            List<SkippedMemberDto> skipped = [];
            foreach (var userId in userIds)
            {
                var skipReason = _projectMemberDomainService.ResolveSkipReason(userId, RoleConstants.ROLE_LEADER, roleNamesByUser, existingMemberUserIds,
                    access.Project.IsQaEnabled);
                if (skipReason != null)
                {
                    skipped.Add(new SkippedMemberDto { UserId = userId, Reason = skipReason });
                    continue;
                }
                addedMembers.Add(ProjectMember.Create(projectId, dto.DocumentTypeId, userId, RoleConstants.ROLE_LEADER, null, null, currentUserId, now));
            }
            return await SaveAddedAsync(access, addedMembers, skipped);
        }

        // Thêm Data / QA từng người hoặc theo nhóm; dự án không QA: gửi thẳng QA → 345, QA vào bằng nhóm bị bỏ qua kèm lý do
        public async Task<AddProjectMemberResultDto> AddMembers(int projectId, AddProjectMemberDto dto)
        {
            _logger.LogInformation($"{nameof(AddMembers)}, projectId={projectId}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.Users.Count == 0 && dto.StaffGroupIds.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Phải chọn ít nhất một người hoặc một nhóm");
            }
            if (dto.Users.Any(user => user.Role is not (RoleConstants.ROLE_DATA or RoleConstants.ROLE_QA)))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"role phải là {RoleConstants.ROLE_DATA} hoặc {RoleConstants.ROLE_QA}");
            }
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, dto.DocumentTypeId, currentUserId, true);
            foreach (var role in dto.Users.Select(user => user.Role).Distinct())
            {
                ProjectMemberDomainService.EnsureRoleEnabled(access.Project, role);
            }
            if (!access.IsAdmin && dto.CompanyPrice.HasValue)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorCompanyPriceForbidden);
            }
            ProjectMemberDomainService.EnsureValidNewMemberPrice(dto.CompanyPrice, dto.ActualPrice);
            var managedByUserId = access.IsAdmin ? dto.ManagedByUserId : access.LeaderUserId;
            if (access.IsAdmin)
            {
                await _projectMemberDomainService.EnsureManagerAsync(projectId, dto.DocumentTypeId, managedByUserId);
            }

            HashSet<string> seenUserIds = [];
            List<(string UserId, string? Role, int? SourceStaffGroupId)> entries = [];
            foreach (var user in dto.Users.Where(user => seenUserIds.Add(user.UserId)))
            {
                entries.Add((user.UserId, user.Role, null));
            }
            foreach (var staffGroupId in dto.StaffGroupIds.Distinct())
            {
                await _staffGroupDomainService.EnsureAccessibleAsync(staffGroupId, currentUserId, access.IsAdmin);
                foreach (var userId in (await _staffGroupRepository.GetMemberUserIdsAsync(staffGroupId)).Where(seenUserIds.Add))
                {
                    entries.Add((userId, null, staffGroupId));
                }
            }
            if (entries.Count > ProjectMemberConst.USERS_PER_REQUEST_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mỗi lần thêm tối đa {ProjectMemberConst.USERS_PER_REQUEST_MAX} người (tính cả người trong nhóm)");
            }

            var roleNamesByUser = await _projectMemberRepository.GetUserRoleNamesAsync(entries.Select(entry => entry.UserId));
            var existingMemberUserIds = await _projectMemberRepository.GetMemberUserIdsAsync(projectId, dto.DocumentTypeId);
            var removedMembers = await _projectMemberRepository.GetRemovedMembersAsync(projectId, dto.DocumentTypeId, entries.Select(entry => entry.UserId).ToList());

            var now = GetVietnamTime();
            List<ProjectMember> addedMembers = [];
            List<SkippedMemberDto> skipped = [];
            foreach (var entry in entries)
            {
                var role = entry.Role ?? _projectMemberDomainService.ResolveGroupMemberRole(roleNamesByUser.GetValueOrDefault(entry.UserId, []));
                var skipReason = _projectMemberDomainService.ResolveSkipReason(entry.UserId, role, roleNamesByUser, existingMemberUserIds,
                    access.Project.IsQaEnabled);
                if (skipReason != null)
                {
                    skipped.Add(new SkippedMemberDto { UserId = entry.UserId, Reason = skipReason });
                    continue;
                }
                var addedMember = ProjectMember.Create(projectId, dto.DocumentTypeId, entry.UserId, role!, managedByUserId, entry.SourceStaffGroupId, currentUserId, now);
                var removedMember = removedMembers.Where(m => m.UserId == entry.UserId && m.Role == role).MaxBy(m => m.Id);
                if (removedMember != null)
                {
                    addedMember.ChangePrice(removedMember.CompanyPrice, removedMember.ActualPrice, currentUserId, now);
                }
                // Giá gửi kèm đè lên giá chép từ dòng đã gỡ; phần bỏ trống giữ giá chép
                addedMember.ChangePrice(dto.CompanyPrice, dto.ActualPrice, currentUserId, now);
                addedMembers.Add(addedMember);
            }
            return await SaveAddedAsync(access, addedMembers, skipped);
        }

        public async Task<ViewProjectMemberDto> Update(int projectId, int memberId, UpdateProjectMemberDto dto)
        {
            _logger.LogInformation($"{nameof(Update)}, projectId={projectId}, memberId={memberId}, dto={JsonSerializer.Serialize(dto)}");
            var member = await FindMemberAsync(projectId, memberId);
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(member.ProjectId, member.DocumentTypeId, currentUserId, true);
            _projectMemberDomainService.EnsureCanTouchMember(access, member);

            var changesManager = dto.ClearManager || dto.ManagedByUserId != null;
            var managedByUserId = dto.ClearManager ? null : dto.ManagedByUserId;
            if (changesManager)
            {
                if (!access.IsAdmin)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorLeaderForbiddenTarget);
                }
                if (member.Role == RoleConstants.ROLE_LEADER)
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest, "Leader không có Leader quản lý");
                }
                await _projectMemberDomainService.EnsureManagerAsync(member.ProjectId, member.DocumentTypeId, managedByUserId);
            }

            var oldData = new { member.Id, member.UserId, member.ManagedByUserId, member.IsActive };
            var now = GetVietnamTime();
            // QA bật lại thì văn bản Data kiểm lúc QA đang tắt (không ai giữ QA) phải vào đợt QA của người đó
            var isQaReactivated = member.Role == RoleConstants.ROLE_QA && dto.IsActive == true && !member.IsActive;
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                if (isQaReactivated)
                {
                    await _submissionAssignmentService.LockPairBeforeSubmissionAsync(access.Project, member.DocumentTypeId);
                }
                var isChanged = false;
                if (changesManager && managedByUserId != member.ManagedByUserId)
                {
                    member.ChangeManager(managedByUserId, currentUserId, now);
                    isChanged = true;
                }
                if (dto.IsActive.HasValue && dto.IsActive.Value != member.IsActive)
                {
                    if (dto.IsActive.Value)
                    {
                        member.Activate(currentUserId, now);
                    }
                    else
                    {
                        member.Deactivate(currentUserId, now);
                    }
                    isChanged = true;
                }

                if (isChanged)
                {
                    // Lưu bật lại trước: luật gắn QA chỉ nhận QA đang hoạt động
                    await _unitOfWork.SaveChangesAsync();
                    var assignedQaDocuments = isQaReactivated
                        ? await _submissionAssignmentService.AssignWaitingToReactivatedQaAsync(member.ProjectId, member.DocumentTypeId, member.UserId, currentUserId, now)
                        : 0;
                    var user = await _userRepository.FindByIdAsync(member.UserId);
                    AddAuditLog(AuditLogConstants.ACTION_PROJECT_MEMBER_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Cập nhật thành viên {user?.UserName ?? member.UserId} của dự án {access.Project.Name} / {access.DocumentType.Name}"
                            + (assignedQaDocuments > 0 ? $", gắn {assignedQaDocuments} văn bản đang chờ QA" : ""),
                        oldData, new { member.Id, member.UserId, member.ManagedByUserId, member.IsActive });
                    await _unitOfWork.SaveChangesAsync();
                }
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Update)}, memberId={memberId}");
                await transaction.RollbackAsync();
                throw;
            }

            return (await _projectMemberQuery.FindByIds([member.Id])).Single();
        }

        // Sửa giá nhiều thành viên trong một lượt: một dòng sai thì cả lượt không lưu
        public async Task<UpdateMemberPricesResultDto> UpdatePrices(int projectId, UpdateMemberPricesDto dto)
        {
            _logger.LogInformation($"{nameof(UpdatePrices)}, projectId={projectId}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.Items.Count == 0 || dto.Items.Count > ProjectMemberConst.MEMBER_PRICES_PER_REQUEST_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mỗi lần sửa từ 1 đến {ProjectMemberConst.MEMBER_PRICES_PER_REQUEST_MAX} thành viên");
            }
            var memberIds = dto.Items.Select(item => item.MemberId).ToList();
            if (memberIds.Distinct().Count() != memberIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "memberId bị trùng trong danh sách");
            }
            var membersById = (await _projectMemberRepository.FindByIdsAsync(projectId, memberIds)).ToDictionary(m => m.Id);
            if (membersById.Count != memberIds.Count)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorMemberNotFound);
            }

            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            Dictionary<int, OperationAccess> accessByDocumentTypeId = [];
            List<ProjectMember> changedMembers = [];
            List<object> oldData = [];
            foreach (var item in dto.Items)
            {
                var member = membersById[item.MemberId];
                if (!accessByDocumentTypeId.TryGetValue(member.DocumentTypeId, out var access))
                {
                    access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, member.DocumentTypeId, currentUserId, true);
                    accessByDocumentTypeId[member.DocumentTypeId] = access;
                }
                if (member.Role == RoleConstants.ROLE_LEADER)
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest, "Leader không có đơn giá");
                }
                _projectMemberDomainService.EnsureCanTouchMember(access, member);
                if (!access.IsAdmin && item.CompanyPrice.HasValue)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorCompanyPriceForbidden);
                }

                var oldPrice = new { MemberId = member.Id, member.UserId, member.CompanyPrice, member.ActualPrice };
                if (member.ChangePrice(item.CompanyPrice, item.ActualPrice, currentUserId, now))
                {
                    changedMembers.Add(member);
                    oldData.Add(oldPrice);
                }
            }
            if (changedMembers.Count == 0)
            {
                return new UpdateMemberPricesResultDto();
            }

            var projectName = accessByDocumentTypeId.Values.First().Project.Name;
            AddAuditLog(AuditLogConstants.ACTION_MEMBER_PRICE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                $"Cập nhật đơn giá {changedMembers.Count} thành viên dự án {projectName}",
                oldData, changedMembers.Select(member => new { MemberId = member.Id, member.UserId, member.CompanyPrice, member.ActualPrice }));
            await _unitOfWork.SaveChangesAsync();

            return new UpdateMemberPricesResultDto
            {
                UpdatedCount = changedMembers.Count,
                Members = await _projectMemberQuery.FindByIds(changedMembers.Select(member => member.Id).ToList()),
            };
        }

        // Gỡ thành viên khỏi cặp: thu hồi văn bản đang giữ, bỏ quản lý của Leader bị gỡ, báo người bị gỡ
        public async Task<RemoveProjectMemberResultDto> Remove(int projectId, int memberId)
        {
            _logger.LogInformation($"{nameof(Remove)}, projectId={projectId}, memberId={memberId}");
            var member = await FindMemberAsync(projectId, memberId);
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(member.ProjectId, member.DocumentTypeId, currentUserId, true);
            _projectMemberDomainService.EnsureCanTouchMember(access, member);
            var user = await _userRepository.FindByIdAsync(member.UserId);
            var oldData = new { member.Id, member.UserId, member.Role, member.ManagedByUserId };
            var now = GetVietnamTime();

            MemberRemoval removal;
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                removal = await _projectMemberDomainService.RemoveMemberAsync(member, currentUserId, now);
                var revoke = removal.Revoke;

                AddAuditLog(AuditLogConstants.ACTION_PROJECT_MEMBER_REMOVE, AuditLogConstants.ACTION_TYPE_DELETE,
                    $"Gỡ {user?.UserName ?? member.UserId} khỏi dự án {access.Project.Name} / {access.DocumentType.Name}, thu hồi {revoke.RevokedDocumentCount} văn bản",
                    oldData, new { revoke.RevokedDocumentCount, revoke.CancelledAssignmentTicketIds, revoke.CancelledQaTicketIds, revoke.CancelledQaOwnershipTicketIds, removal.UnmanagedMemberIds });
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                await NotifyMembershipChangedAsync(NotificationConst.TYPE_MEMBER_REMOVED, member.ProjectId, member.DocumentTypeId, [member.UserId]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Remove)}, memberId={memberId}");
                await transaction.RollbackAsync();
                throw;
            }

            return new RemoveProjectMemberResultDto
            {
                RevokedDocumentCount = removal.Revoke.RevokedDocumentCount,
                KeptDocumentCount = removal.Revoke.KeptDocumentCount,
                CancelledAssignmentTicketIds = removal.Revoke.CancelledAssignmentTicketIds,
                CancelledQaTicketIds = removal.Revoke.CancelledQaTicketIds,
                UnmanagedMemberCount = removal.UnmanagedMemberIds.Count,
            };
        }

        private async Task<ProjectMember> FindMemberAsync(int projectId, int memberId)
        {
            var member = await _projectMemberRepository.FindByIdAsync(memberId);
            if (member == null || member.ProjectId != projectId)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorMemberNotFound);
            }
            return member;
        }

        // Lưu thành viên vừa thêm (người bị bỏ qua chỉ trả kèm lý do), báo từng người được thêm
        private async Task<AddProjectMemberResultDto> SaveAddedAsync(OperationAccess access, List<ProjectMember> addedMembers, List<SkippedMemberDto> skipped)
        {
            if (skipped.Count > 0)
            {
                var fullNames = await _projectMemberQuery.FindFullNames(skipped.Select(item => item.UserId).ToList());
                skipped.ForEach(item => item.FullName = fullNames.GetValueOrDefault(item.UserId));
            }
            if (addedMembers.Count == 0)
            {
                return new AddProjectMemberResultDto { Skipped = skipped };
            }

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _projectMemberRepository.AddRangeAsync(addedMembers);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_MEMBER_ADD, AuditLogConstants.ACTION_TYPE_CREATE,
                    $"Thêm {addedMembers.Count} thành viên vào dự án {access.Project.Name} / {access.DocumentType.Name}, bỏ qua {skipped.Count}",
                    null, addedMembers.Select(member => new { member.UserId, member.Role, member.ManagedByUserId, member.SourceStaffGroupId, member.CompanyPrice, member.ActualPrice }));
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                await NotifyMembershipChangedAsync(NotificationConst.TYPE_MEMBER_ADDED, access.Project.Id, access.DocumentType.Id,
                    addedMembers.Select(member => member.UserId).ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(SaveAddedAsync)}, projectId={access.Project.Id}, documentTypeId={access.DocumentType.Id}");
                await transaction.RollbackAsync();
                throw;
            }

            return new AddProjectMemberResultDto
            {
                AddedCount = addedMembers.Count,
                Added = await _projectMemberQuery.FindByIds(addedMembers.Select(member => member.Id).ToList()),
                Skipped = skipped,
            };
        }

        // Báo từng người vừa được thêm vào / gỡ khỏi cặp, trừ chính người bấm; câu thêm theo vai trò của họ trong cặp
        private async Task NotifyMembershipChangedAsync(string type, int projectId, int documentTypeId, List<string> userIds)
        {
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = type,
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                UserIds = userIds,
                ActorUserId = getCurrentUserId(),
                ExcludeActor = true,
            });
        }
    }
}
