using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Core.Interfaces.Queries
{
    public interface INotificationQuery
    {
        Task<List<QaReturnedDailyDto>> GetQaReturnedDailyAsync(DateTime fromDate, DateTime toDateExclusive);
        Task<BaseResponsePagingDto<ViewNotificationDto>> FindMyPaging(FindPagingMyNotificationDto dto, string userId);
        Task<List<ViewReturnedSubmissionDto>> FindReturnedSubmissions(List<int> submissionIds);
    }
}
