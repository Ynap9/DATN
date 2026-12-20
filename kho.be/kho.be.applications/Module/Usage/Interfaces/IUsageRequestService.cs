using kho.be.applications.Module.Usage.Dtos.UsageRequest;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IUsageRequestService
    {
        Task<CreateUsageRequestResultDto> Create(CreateUsageRequestDto dto);
        void Cancel(int id);
        PagingResult<GetListUsageRequestDto> FindMyPaging(FindPagingMyUsageRequestDto dto);
        PagingResult<GetListUsageRequestDto> FindPaging(FindPagingUsageRequestDto dto);
        PagingResult<GetListUsageRequestDto> FindStatePaging(FindPagingStateUsageRequestDto dto);
        FindUsageRequestByIdDto FindById(int id);
        string FindEvidenceUrl(int id);
        Task ReviewItems(int id, ReviewUsageRequestItemsDto dto);
        Task SubmitToState(int id);
        Task StateReview(int id, StateReviewUsageRequestDto dto);
        Task SubmitBatch(int id);
        Task ApproveBatch(int id, ApproveUsageRequestBatchDto dto);
        Task ReturnBatch(int id, ReturnUsageRequestBatchDto dto);
        void ConfirmPaid(int id);
    }
}
