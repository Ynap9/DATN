using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewCostProjectPagingDto : BaseResponsePagingDto<GetListCostProjectDto>
    {
        public ViewCostProjectSummaryDto Summary { get; set; } = new();
    }
}
