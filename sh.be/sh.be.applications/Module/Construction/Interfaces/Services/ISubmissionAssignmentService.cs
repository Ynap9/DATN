using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;

namespace sh.be.applications.Module.Construction.Interfaces.Services
{
    // Điểm Thi công gọi vào luật phân việc; Vận hành (Operation) implement. Implement được SaveChanges, không mở / commit transaction.
    public interface ISubmissionAssignmentService
    {
        // null = xem được mọi văn bản của cặp; khác null = chỉ văn bản có SubmissionUser.UserId = giá trị này
        Task<string?> ResolveRestrictedUserIdAsync(int projectId, int documentTypeId, string userId);
        Task EnsureCanViewAsync(Submission submission, string userId);
        Task EnsureCanCheckAsync(Submission submission, string userId);
        // Gọi đầu transaction Check / chấm QA, trước khi khoá dòng văn bản
        Task LockPairBeforeSubmissionAsync(Project project, int documentTypeId);
        Task AssignCheckedToQaAsync(Submission submission, string userId, DateTime now);
        // Văn bản cùng cặp đã về Chờ QA vì import đổi ô: vào đợt QA của QA phụ trách theo lô, không gọi EnsureCanCheckAsync vì người import không phải người giữ
        Task AssignReimportedToQaAsync(List<Submission> submissions, string userId, DateTime now);
        // QA vừa bật lại (đã lưu, cặp đã khoá): văn bản Đã kiểm, Chưa QA, chưa ai giữ QA trong nút người đó phụ trách vào đợt QA theo lô; trả số văn bản đã gắn
        Task<int> AssignWaitingToReactivatedQaAsync(int projectId, int documentTypeId, string qaUserId, string userId, DateTime now);
        // Trả người nhập đang giữ văn bản lúc QA chấm (đọc trước khi lần trả thứ 3 đưa văn bản về pool), null khi không ai giữ
        Task<string?> ApplyQaResultToAssignmentAsync(Submission submission, int newStatusQa, string userId, DateTime now);
        Task ReleaseDeletedSubmissionsAsync(List<Submission> submissions, string userId, DateTime now);
        // Dự án còn phụ trách QA theo hộp / hồ sơ đang hoạt động (chấm toàn bộ) hay không; dùng để chặn bật chấm mẫu giữa chừng
        Task<bool> HasActiveQaOwnershipAsync(int projectId);
        // QA được phân chấm người nhập đó ở cặp (dự án chấm mẫu); null = chưa phân
        Task<string?> FindSampleReviewerAsync(int projectId, int documentTypeId, string dataUserId);
    }
}
