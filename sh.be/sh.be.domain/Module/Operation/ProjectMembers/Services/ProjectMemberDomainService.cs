using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.DocumentTypes.Entities;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Operation.ProjectMembers.Services
{
    public class ProjectMemberDomainService
    {
        private readonly IProjectMemberRepository _projectMemberRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly QaAssignmentDomainService _qaAssignmentDomainService;

        public ProjectMemberDomainService(IProjectMemberRepository projectMemberRepository, IRoleRepository roleRepository,
            QaAssignmentDomainService qaAssignmentDomainService)
        {
            _projectMemberRepository = projectMemberRepository;
            _roleRepository = roleRepository;
            _qaAssignmentDomainService = qaAssignmentDomainService;
        }

        // Mỗi giá có mặt nằm trong 0..PRICE_MAX; thực nhận không cần giá công ty, chỉ không vượt giá công ty khi có cả hai
        public static void EnsureValidPrice(decimal? companyPrice, decimal? actualPrice)
        {
            if (companyPrice is < 0 or > PriceConst.PRICE_MAX || actualPrice is < 0 or > PriceConst.PRICE_MAX || actualPrice > companyPrice)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorPriceInvalid);
            }
        }

        public async Task<OperationAccess> EnsureCanManageAsync(int projectId, int documentTypeId, string currentUserId, bool requireOpenProject)
        {
            var project = await _projectMemberRepository.FindProjectAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var documentType = await _projectMemberRepository.FindDocumentTypeAsync(documentTypeId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeNotFound);
            if (!await _projectMemberRepository.IsDocumentTypeInProjectAsync(projectId, documentTypeId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeNotInProject);
            }
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            // Dự án Lưu trữ chỉ Admin thấy: người khác nhận 303 như dự án không tồn tại
            if (!isAdmin && project.Status == ProjectConst.ARCHIVED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            }
            // Dự án Lưu trữ chỉ Admin thao tác nên Admin vẫn sửa được thành viên
            if (requireOpenProject && !ProjectConst.MEMBER_OPEN_STATUSES.Contains(project.Status) && !(isAdmin && project.Status == ProjectConst.ARCHIVED))
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorProjectClosed);
            }

            if (isAdmin)
            {
                return new OperationAccess(project, documentType, true, null);
            }
            _ = await _projectMemberRepository.FindActiveLeaderAsync(projectId, documentTypeId, currentUserId)
                ?? throw new UserFriendlyException(ErrorCodes.OperationErrorNotProjectLeader);
            return new OperationAccess(project, documentType, false, currentUserId);
        }

        // Leader của cặp thao tác trên mọi Data / QA của cặp, không đụng dòng Leader
        public void EnsureCanTouchMember(OperationAccess access, ProjectMember member)
        {
            if (!access.IsAdmin && member.Role == RoleConstants.ROLE_LEADER)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorLeaderForbiddenTarget);
            }
        }

        // Dự án không QA thì không nhận vai trò QA (345); vai trò khác không chặn
        public static void EnsureRoleEnabled(Project project, string role)
        {
            if (role == RoleConstants.ROLE_QA)
            {
                project.EnsureQaEnabled();
            }
        }

        public string? ResolveSkipReason(string userId, string? role, Dictionary<string, List<string>> roleNamesByUser, HashSet<string> existingMemberUserIds,
            bool isQaEnabled)
        {
            if (!roleNamesByUser.TryGetValue(userId, out var roleNames))
            {
                return ProjectMemberConst.SKIP_REASON_USER_NOT_FOUND;
            }
            if (existingMemberUserIds.Contains(userId))
            {
                return ProjectMemberConst.SKIP_REASON_ALREADY_MEMBER;
            }
            if (role == null || !roleNames.Contains(role))
            {
                return ProjectMemberConst.SKIP_REASON_INVALID_ROLE;
            }
            if (role == RoleConstants.ROLE_QA && !isQaEnabled)
            {
                return ProjectMemberConst.SKIP_REASON_QA_DISABLED;
            }
            return null;
        }

        public string? ResolveGroupMemberRole(List<string> roleNames)
        {
            return RoleConstants.EXCLUSIVE_STAFF_ROLES.FirstOrDefault(roleNames.Contains);
        }

        // Dòng thành viên của người dùng có vai trò không còn trong danh sách vai trò mới
        public static List<ProjectMember> SelectMembersLosingRole(IEnumerable<ProjectMember> members, IReadOnlyCollection<string> roleNames)
        {
            return members.Where(member => !roleNames.Contains(member.Role)).ToList();
        }

        // Gỡ thành viên khỏi cặp: thu hồi văn bản đang giữ rồi gỡ dòng
        public async Task<RevokeOnRemoveResult> RemoveMemberAsync(ProjectMember member, string? removedBy, DateTime now)
        {
            var revoke = await RevokeHeldDocumentsAsync(member, removedBy, now);
            // Gỡ người nhập thì bỏ dòng phân QA của người đó; gỡ QA thì các người nhập QA đó chấm (trong cặp này) về "chưa phân"
            foreach (var assignment in await _projectMemberRepository.GetReviewerAssignmentsOfMemberAsync(member.ProjectId, member.DocumentTypeId, member.Role, member.UserId))
            {
                assignment.Remove(removedBy, now);
            }
            member.Remove(removedBy, now);
            return revoke;
        }

        private async Task<RevokeOnRemoveResult> RevokeHeldDocumentsAsync(ProjectMember member, string? modifiedBy, DateTime now)
        {
            var revokedCount = 0;
            List<int> examinedTicketIds = [];
            List<int> cancelledAssignmentTicketIds = [];
            List<int> cancelledQaTicketIds = [];
            List<int> cancelledQaOwnershipTicketIds = [];

            if (member.Role == RoleConstants.ROLE_DATA)
            {
                foreach (var ticket in await _projectMemberRepository.GetActiveAssignmentTicketsAsync(member.ProjectId, member.DocumentTypeId, member.UserId, RoleConstants.ROLE_DATA))
                {
                    examinedTicketIds.Add(ticket.Id);
                    // Phiếu chấm mẫu chưa xong của phiếu nhập liệu bị huỷ: văn bản chưa đạt bỏ dòng QA, văn bản chưa kiểm / bị trả về pool như dưới
                    foreach (var sampleTicket in await _projectMemberRepository.GetOpenSampleTicketsByDataTicketsAsync([ticket.Id]))
                    {
                        await _qaAssignmentDomainService.CancelTicketAsync(sampleTicket, modifiedBy, now);
                        cancelledQaTicketIds.Add(sampleTicket.Id);
                    }
                    var releasedCount = await _projectMemberRepository.ReleaseEntryNotCheckedAsync(ticket.Id);
                    if (releasedCount == 0)
                    {
                        continue;
                    }
                    revokedCount += releasedCount;
                    ticket.DecreaseDocuments(releasedCount, modifiedBy, now);
                    if (ticket.Status == AssignmentConst.STATUS_CANCELLED)
                    {
                        cancelledAssignmentTicketIds.Add(ticket.Id);
                    }
                }
            }
            else if (member.Role == RoleConstants.ROLE_QA)
            {
                foreach (var ticket in await _projectMemberRepository.GetOpenQaTicketsAsync(member.ProjectId, member.DocumentTypeId, member.UserId))
                {
                    examinedTicketIds.Add(ticket.Id);
                    revokedCount += await _qaAssignmentDomainService.CancelTicketAsync(ticket, modifiedBy, now);
                    cancelledQaTicketIds.Add(ticket.Id);
                }
                foreach (var ownershipTicket in await _projectMemberRepository.GetActiveAssignmentTicketsAsync(member.ProjectId, member.DocumentTypeId, member.UserId, RoleConstants.ROLE_QA))
                {
                    ownershipTicket.Cancel(modifiedBy, now);
                    cancelledQaOwnershipTicketIds.Add(ownershipTicket.Id);
                }
            }

            var keptCount = examinedTicketIds.Count == 0 ? 0 : await _projectMemberRepository.CountKeptDocumentsAsync(member.Role, examinedTicketIds);
            return new RevokeOnRemoveResult(revokedCount, keptCount, cancelledAssignmentTicketIds, cancelledQaTicketIds, cancelledQaOwnershipTicketIds);
        }
    }

    public record OperationAccess(Project Project, DocumentType DocumentType, bool IsAdmin, string? LeaderUserId);

    public record RevokeOnRemoveResult(int RevokedDocumentCount, int KeptDocumentCount, List<int> CancelledAssignmentTicketIds, List<int> CancelledQaTicketIds,
        List<int> CancelledQaOwnershipTicketIds);
}
