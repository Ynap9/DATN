using kho.be.applications.Base.Dtos.Search;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.domain.Module.Archive.Entities;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IFullTextSearchService
    {
        PagingResult<GetListFullTextDocumentDto> SearchDocuments(FindPagingFullTextDto dto, List<int>? groupIds, SearchReaderScopeDto? reader, IQueryable<ArchiveDossier> visibleDossiers);
        List<string> Suggest(string? keyword, SearchReaderScopeDto? reader, IQueryable<ArchiveDossier> visibleDossiers);
    }
}
