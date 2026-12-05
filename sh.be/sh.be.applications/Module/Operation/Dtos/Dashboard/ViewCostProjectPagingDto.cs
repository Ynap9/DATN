using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewCostProjectPagingDto : BaseResponsePagingDto<GetListCostProjectDto>
    {
        public ViewCostMoneyDto Summary { get; set; } = new();
    }
}
