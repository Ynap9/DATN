using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.applications.Module.Usage.Dtos.ArchiveSearch;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IArchiveSearchService
    {
        PagingResult<GetListPublicDossierDto> SearchDossiers(FindPagingPublicDossierDto dto);
        PagingResult<GetListFullTextDocumentDto> SearchFullText(FindPagingFullTextDto dto);
        List<string> Suggest(string? keyword);
        FindPublicDossierByIdDto FindPublicDossier(int id);
        List<GetListPublicDocumentDto> FindPublicDocuments(int dossierId);
        Task<ViewReadingCopyDto> FindPublicReadingCopy(int documentId);
        List<GetListPublicTopicDto> FindPublicTopics();
        List<GetListPublicFondsDto> FindPublicFonds();
        List<GetListPublicDocumentTypeDto> FindPublicDocumentTypes();
        ReaderScopeDto FindCurrentReaderScope();
        List<int> FindVisibleDossierIds(List<int> dossierIds);
    }
}
