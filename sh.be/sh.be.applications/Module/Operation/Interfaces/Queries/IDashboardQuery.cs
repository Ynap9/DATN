using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Module.Operation.Dtos.Dashboard;
using sh.be.domain.Module.Operation.Dashboards.Services;

namespace sh.be.applications.Module.Operation.Interfaces.Queries
{
    public interface IDashboardQuery
    {
        Task<List<DashboardDocumentCount>> FindDocumentCounts(List<SubmissionPairDto>? pairs, string? dataHolderUserId);
        Task<List<DashboardDayCountDto>> FindLastCheckedDays(List<SubmissionPairDto>? pairs);
        Task<List<DashboardDayCountDto>> FindLastQaPassedDays(List<SubmissionPairDto>? pairs);
        Task<List<SubmissionPairDto>> FindQaEnabledPairs();
        Task<List<DashboardProjectPairDto>> FindLeaderPairs(string leaderUserId);
        Task<List<DashboardProjectDto>> FindProjects(List<int>? statuses, List<int>? projectIds);
        Task<List<int>> FindMemberProjectIds(string userId, bool includeRemoved);
        Task<List<SubmissionPairDto>> FindStaffPairs(string userId);
        Task<List<DashboardManagedMemberDto>> FindPairDataMembers(string leaderUserId);
        Task<Dictionary<string, int>> CountHoldingNotChecked(List<SubmissionPairDto> pairs, List<string> userIds);
        Task<List<DashboardHeldReturnedDto>> FindHeldReturned(string userId);
        Task<List<DashboardQaWaitingDto>> FindQaWaiting(string userId);
        Task<DateTime?> FindOldestOpenQaBatchDate(string userId);
        Task<int> CountFailedBackgroundTasks(DateTime fromDate, DateTime toDateExclusive);
    }
}
