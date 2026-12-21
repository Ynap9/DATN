using kho.be.applications.Module.Archive.Dtos.SignatureCheck;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface ISignatureCheckService
    {
        int StartCheck(StartSignatureCheckDto dto);
        void StartScheduled();
        Task<SignatureCheckResultDto> RunFromTask(int backgroundTaskId, IBackgroundTaskProgress progress);
        ViewSignatureCheckRunDto? FindLatestRun(bool succeededOnly);
        ViewSignatureCheckRunDto FindRun(int backgroundTaskId);
        PagingResult<ViewSignatureCheckRunDto> FindRunPaging(FindPagingSignatureCheckRunDto dto);
        PagingResult<ViewSignatureCheckItemDto> FindItemPaging(int backgroundTaskId, FindPagingSignatureCheckItemDto dto);
        Task<CreateResignBatchResultDto> CreateResignBatch(CreateResignBatchDto dto);
        List<ViewDocumentVersionDto> FindDocumentVersions(int documentId);
        ViewDocumentVersionFileUrlDto FindVersionFileUrl(int versionId);
    }
}
