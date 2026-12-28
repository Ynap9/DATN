using kho.be.applications.Module.Archive.Dtos.SearchIndex;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface ISearchIndexService
    {
        void Enqueue(int dossierId);
        void RemoveDestroyedDocuments(List<int> documentIds);
        Task IndexQueuedDossiers();
        void Reconcile();
        ViewSearchIndexStatusDto FindStatus();
        PagingResult<ViewSearchIndexErrorDto> FindErrorPaging(FindPagingSearchIndexErrorDto dto);
        PagingResult<ViewSearchIndexPageDto> FindPagePaging(FindPagingSearchIndexPageDto dto);
        void Retry(int dossierId);
        int StartRebuild(StartSearchRebuildDto dto);
        Task<SearchRebuildResultDto> RebuildFromJob(IBackgroundTaskProgress progress);
    }
}
