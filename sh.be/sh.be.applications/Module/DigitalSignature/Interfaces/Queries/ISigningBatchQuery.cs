using sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.DigitalSignature.Interfaces.Queries
{
    public interface ISigningBatchQuery
    {
        Task<FindSigningBatchByIdDto?> FindById(int id);
        Task<FindSigningBatchByIdDto?> FindRunning(string createdBy);
        Task<BaseResponsePagingDto<GetListSigningBatchDto>> FindPaging(FindPagingSigningBatchDto dto, string? ownerUserId);
        Task<List<GetListSigningBatchFileDto>> GetFiles(int signingBatchId);
    }
}
