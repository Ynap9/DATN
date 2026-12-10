using sh.be.domain.Module.Construction.DocumentTypes.Entities;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;

namespace sh.be.domain.Module.Operation.ProjectMembers.Repositories
{
    public interface IProjectMemberRepository
    {
        Task<Project?> FindProjectAsync(int projectId);
        Task<DocumentType?> FindDocumentTypeAsync(int documentTypeId);
        Task<bool> IsDocumentTypeInProjectAsync(int projectId, int documentTypeId);
        Task<ProjectMember?> FindByIdAsync(int id);
        Task<List<ProjectMember>> FindByIdsAsync(int projectId, List<int> memberIds);
        Task<ProjectMember?> FindActiveLeaderAsync(int projectId, int documentTypeId, string userId);
        Task<HashSet<string>> GetMemberUserIdsAsync(int projectId, int documentTypeId);
        Task<List<ProjectMember>> GetActiveMembersAsync(int projectId, int? documentTypeId);
        Task<List<ProjectMember>> GetRemovedMembersAsync(int projectId, int documentTypeId, List<string> userIds);
        Task AddRangeAsync(IEnumerable<ProjectMember> projectMembers);
        Task<List<ProjectMember>> GetMembersOfUserAsync(string userId, IReadOnlyCollection<int> projectStatuses);
        Task<List<AssignmentTicket>> GetActiveAssignmentTicketsAsync(int projectId, int documentTypeId, string userId, string role);
        Task<int> ReleaseEntryNotCheckedAsync(int assignmentTicketId);
        Task<List<QaTicket>> GetOpenQaTicketsAsync(int projectId, int documentTypeId, string userId);
        // Phiếu chấm mẫu chưa xong (chờ bốc / đang chấm / đang bị trả) của các phiếu nhập liệu
        Task<List<QaTicket>> GetOpenSampleTicketsByDataTicketsAsync(IReadOnlyCollection<int> dataTicketIds);
        Task<int> CountKeptDocumentsAsync(string role, IReadOnlyCollection<int> ticketIds);
        Task<Dictionary<string, List<string>>> GetUserRoleNamesAsync(IEnumerable<string> userIds);
        // Dòng phân QA theo người nhập liên quan thành viên: vai trò Data thì dòng của người đó, vai trò QA thì mọi dòng QA đó phụ trách, trong cùng cặp
        Task<List<QaReviewerAssignment>> GetReviewerAssignmentsOfMemberAsync(int projectId, int documentTypeId, string role, string userId);
    }
}
