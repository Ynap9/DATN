using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;

namespace sh.be.domain.Module.Construction.QaAssignments.Repositories
{
    public interface IQaTicketRepository
    {
        Task<QaTicket?> FindByIdAsync(int id);
        Task<bool> IsProjectArchivedAsync(int projectId);
        Task<QaTicket?> FindBySubmissionAsync(int submissionId);
        void Add(QaTicket ticket);
        Task<int> CountNotPassedAsync(int ticketId);
        Task<int> TryConcludeAsync(int ticketId, string newStatus);
        Task<int> TryCancelAsync(int ticketId);
        Task<int> ReleaseNotPassedAsync(int ticketId);
        Task<List<int>> GetIdsInOpenTicketAsync(IReadOnlyCollection<int> submissionIds);
        Task AddQaAssignmentsAsync(IList<SubmissionUser> qaAssignments);
        Task<List<QaCandidate>> GetCandidatesAsync(int projectId, int documentTypeId);
        Task<bool> AnyEnteredByAsync(IReadOnlyCollection<int> submissionIds, string userId);
        Task<List<(int ProjectId, int DocumentTypeId)>> GetLeaderPairsAsync(string userId);
        // Dự án còn phiếu chấm mẫu chưa xong (WAITING / ACTIVE / REJECTED)
        Task<bool> AnyOpenSampleTicketAsync(int projectId);
        // Dự án đã có văn bản vào QA: phiếu QA chưa huỷ, văn bản đã được giao QA, lượt chấm QA, hoặc văn bản mang trạng thái QA khác Chưa QA
        Task<bool> AnyQaActivityAsync(int projectId);
        // Dòng giữ QA của văn bản (đang theo dõi)
        Task<SubmissionUser?> FindQaHolderAsync(int submissionId);
        // Dòng giữ QA của phiếu (đang theo dõi)
        Task<List<SubmissionUser>> GetQaHoldersAsync(int ticketId);
        // Văn bản đang có người giữ QA ở phiếu khác
        Task<List<int>> GetHeldByOtherTicketAsync(IReadOnlyCollection<int> submissionIds, int ticketId);
        // Số mẫu đã có lượt chấm đầu và số mẫu sai ở lượt đầu, tính từ đầu vòng (bỏ lượt tự đạt)
        Task<(int ReviewedCount, int FailedCount)> CountFirstSampleReviewsAsync(int ticketId, DateTime roundStartedDate);
        // Mẫu đã bị chấm Không đạt ít nhất một lần từ đầu vòng
        Task<List<int>> GetFailedSampleIdsAsync(int ticketId, DateTime roundStartedDate);
        void DeleteQaHolders(IEnumerable<SubmissionUser> holders);
        Task ReloadAsync(QaTicket ticket);
    }
}
