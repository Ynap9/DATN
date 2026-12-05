using sh.be.applications.Module.Ai.Dtos.AiModel;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Ai.Interfaces.Queries
{
    public interface IAiModelQuery
    {
        Task<BaseResponsePagingDto<GetListAiModelDto>> FindPaging(FindPagingAiModelDto dto);
        Task<FindAiModelByIdDto?> FindById(int id);
    }
}
