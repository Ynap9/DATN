using sh.be.applications.Module.Core.Dtos.BackgroundTask;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Core.Interfaces.Queries
{
    // leaderUserId null = Admin xem hết; có giá trị = chỉ tác vụ của dự án người đó là Leader đang hoạt động
    public interface IBackgroundTaskQuery
    {
        Task<BaseResponsePagingDto<ViewBackgroundTaskDto>> FindPaging(FindPagingBackgroundTaskDto dto, string? leaderUserId);
        Task<FindBackgroundTaskByIdDto?> FindById(int id, string? leaderUserId);
    }
}
