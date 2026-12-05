using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewCostUserPagingDto : BaseResponsePagingDto<GetListCostUserDto>
    {
        public ViewCostMoneyDto Summary { get; set; } = new();
    }
}
