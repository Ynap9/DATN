using sh.be.applications.Module.Ai.Dtos.AiModel;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Ai.Interfaces.Services
{
    public interface IAiModelService
    {
        Task<BaseResponsePagingDto<GetListAiModelDto>> FindPaging(FindPagingAiModelDto dto);
        Task<FindAiModelByIdDto> FindById(int id);
        Task<int> Create(CreateAiModelDto dto);
        Task Update(int id, UpdateAiModelDto dto);
        Task Delete(int id);
    }
}
