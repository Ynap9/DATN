using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Usage.Dtos.UsageCopy;
using kho.be.domain.Module.Usage.Entities;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IUsageCopyService
    {
        Task<UsageCopyFileDto> OpenReadingCopy(int documentId);
        List<GetListUsageCopyDto> FindByRequest(int requestId);
        UsageCopyTaskResultDto IssueCopies(IssueUsageCopyDto dto);
        UsageCopyTaskResultDto BuildDip(IssueUsageCopyDto dto);
        UsageCopyTaskResultDto ReissueCopies(ReissueUsageCopyDto dto);
        UsageCopyTaskResultDto PackageDip(PackageUsageDipDto dto);
        Task<UsageCopySigningBatchResultDto> CreateSigningBatch(CreateUsageCopySigningBatchDto dto);
        void MarkPaperIssued(MarkPaperIssuedDto dto);
        Task<UsageCopyFileDto> Download(int id);
        Task ExecuteTask(UsageCopyTaskParametersDto parameters, string userId, IBackgroundTaskProgress progress);
        void FailInterrupted(UsageCopyTaskParametersDto parameters, string errorText);
        Task PurgeExpired();
        Task NotifyCopiesReady(UsageRequest request, IReadOnlyCollection<UsageCopy> copies, string? actorUserId);
        void SyncReadingCopies(UsageRequest request, IReadOnlyCollection<UsageRequestItem> grantedItems, string issuedBy, DateTime now);
    }
}
