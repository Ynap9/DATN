using kho.be.applications.Module.Usage.Dtos.PublishRequest;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IPublishRequestService
    {
        PagingResult<GetListPublishRequestDto> FindRequestPaging(FindPagingPublishRequestDto dto);
        FindPublishRequestByIdDto FindRequestById(int id);
        Task<CreatePublishRequestResultDto> CreateRequest(CreatePublishRequestDto dto);
        Task<ApprovePublishRequestResultDto> ApproveRequest(int id, DecidePublishRequestDto dto);
        Task RejectRequest(int id, DecidePublishRequestDto dto);
    }
}
