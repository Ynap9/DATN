using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;

namespace sh.be.domain.Module.Operation.Assignments.Repositories
{
    public interface IAssignmentRepository
    {
        Task LockPairAsync(int projectId, int documentTypeId);
        Task<ProjectMember?> FindActiveMemberAsync(int projectId, int documentTypeId, string userId, string role);
        // Thành viên chưa gỡ của cặp, kể cả đang tắt (IsActive = false)
        Task<ProjectMember?> FindMemberAsync(int projectId, int documentTypeId, string userId, string role);
        Task<List<QaReviewerAssignment>> GetReviewerAssignmentsAsync(int projectId, int documentTypeId, IReadOnlyCollection<string> dataUserIds);
        void AddReviewerAssignment(QaReviewerAssignment assignment);
        Task<string?> FindSampleReviewerAsync(int projectId, int documentTypeId, string dataUserId);
        Task<List<AssignmentSubmissionRow>> GetSubmissionRowsAsync(int projectId, int documentTypeId, List<string>? boxes);
        Task<HashSet<int>> GetSubmissionIdsCheckedByAsync(List<int> submissionIds, string userId);
        Task<HashSet<(int SubmissionId, string UserId)>> GetSubmissionCheckersAsync(List<int> submissionIds, List<string> userIds);
        // Số văn bản mỗi người kiểm lần đầu theo từng ngày, mọi dự án, trong [fromDate, toDate)
        List<ProductivityDayRow> GetProductivityDays(List<string> userIds, DateTime fromDate, DateTime toDate);
        // Số văn bản Data mỗi người đang giữ lúc 0 giờ ở mọi dự án: nhận trước 0 giờ và còn chưa kiểm, hoặc mới kiểm trong hôm nay
        List<DataBacklogRow> GetDataBacklogs(List<string> userIds, DateTime dayStart);
        Task<List<QaOwnership>> GetActiveQaOwnershipsAsync(int projectId, int documentTypeId);
        Task<List<Submission>> GetWaitingQaSubmissionsInOwnedNodesAsync(int projectId, int documentTypeId, string qaUserId);
        // Dự án đã bật chấm mẫu (QaSamplingConfig.IsEnabled)
        Task<bool> IsQaSamplingEnabledAsync(int projectId);
        // Dự án còn phiếu phụ trách QA theo hộp / hồ sơ đang hoạt động
        Task<bool> HasActiveQaOwnershipAsync(int projectId);
        Task<AssignmentTicket?> FindTicketByIdAsync(int id);
        // Văn bản chưa xoá đang thuộc phiếu nhập liệu (người giữ Data trỏ phiếu)
        Task<List<SampleSourceRow>> GetDataTicketDocumentsAsync(int dataTicketId);
        // Dòng giữ Data của phiếu nhập liệu (đang theo dõi)
        Task<List<SubmissionUser>> GetDataHoldersOfTicketAsync(int dataTicketId);
        // Phiếu chấm mẫu chưa huỷ của các phiếu nhập liệu (đang theo dõi)
        Task<List<QaTicket>> GetSampleTicketsByDataTicketsAsync(IReadOnlyCollection<int> dataTicketIds);
        // Phiếu chấm mẫu chờ bốc của mọi phiếu nhập liệu của người nhập trong cặp (đang theo dõi)
        Task<List<QaTicket>> GetWaitingSampleTicketsOfEntryUserAsync(int projectId, int documentTypeId, string entryUserId);
        // Phiếu nhập liệu đang hoạt động của người nhập trong cặp (đang theo dõi)
        Task<List<AssignmentTicket>> GetActiveDataTicketsAsync(int projectId, int documentTypeId, string entryUserId);
        Task<QaTicket?> FindOpenQaBatchAsync(int projectId, int documentTypeId, string qaUserId, int addedCount);
        void AddTicket(AssignmentTicket ticket);
        void AddTicketItems(List<AssignmentTicketItem> items);
        void AddQaTicket(QaTicket qaTicket);
        Task AddHoldersAsync(List<SubmissionUser> holders);
        Task<SubmissionUser?> FindHolderAsync(int submissionId, string role);
        void DeleteHolder(SubmissionUser holder);
        Task<List<SubmissionUser>> GetHoldersAsync(List<int> submissionIds);
        Task<bool> IsMemberAsync(int projectId, int documentTypeId, string userId);
        Task<int> CountDataNotDoneAsync(int ticketId, bool isQaEnabled);
        Task<int> TryMarkDoneAsync(int ticketId, DateTime doneAt);
        Task<List<AssignmentHolderRow>> GetHolderRowsAsync(int projectId, int documentTypeId, string role, string userId, List<AssignmentItem> items);
        Task<int> DeleteUnfinishedHoldersAsync(string role, string userId, List<int> submissionIds);
        Task<List<AssignmentTicketItem>> GetTicketItemsAsync(int ticketId);
        void RemoveTicketItems(List<AssignmentTicketItem> items);
        Task<List<QaTicket>> FindQaBatchesAsync(List<int> qaTicketIds);
        Task<int> CountNotPassedInQaBatchAsync(int qaTicketId);
        Task<int> DecreaseQaBatchDocumentsAsync(int qaTicketId, int count, string? modifiedBy, DateTime modifiedDate);
        Task<int> DecreaseOwnershipDocumentsAsync(int ticketId, int count, string? modifiedBy, DateTime modifiedDate);
    }
}
