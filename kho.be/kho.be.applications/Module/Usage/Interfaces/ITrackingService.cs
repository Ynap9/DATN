using kho.be.applications.Module.Usage.Dtos.Tracking;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface ITrackingService
    {
        PagingResult<GetListTrackingDto> FindPaging(FindPagingTrackingDto dto);
        Task<TrackingRemindResultDto> RemindDue();
    }
}
