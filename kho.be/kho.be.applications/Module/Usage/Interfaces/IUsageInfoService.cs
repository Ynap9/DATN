using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using kho.be.applications.Module.Usage.Dtos.UsageRequest;
using kho.be.domain.Module.Usage.Entities;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IUsageInfoService
    {
        UsageInfoCatalogOptionsDto FindCatalogFieldOptions();
        Task<CreateUsageRequestResultDto> Create(CreateUsageInfoRequestDto dto);
        Task<ReviewUsageInfoResultDto> Review(int id, ReviewUsageInfoRequestDto dto);
        Task UploadResult(int id, UploadUsageInfoResultDto dto);
        string FindResultFileUrl(int id, string? objectKey);
        Task SubmitResult(int id);
        Task<ApproveUsageInfoResultResultDto> ApproveResult(int id, ApproveUsageInfoResultDto dto);
        Task<UsageInfoSigningBatchResultDto> CreateSigningBatch(int id, CreateUsageInfoSigningBatchDto dto);
        Task ReturnResult(int id, ReturnUsageInfoResultDto dto);
        Task DeliverPaper(int id);
        UsageCopy? FinishResult(UsageRequest request, string? userId);
    }
}
