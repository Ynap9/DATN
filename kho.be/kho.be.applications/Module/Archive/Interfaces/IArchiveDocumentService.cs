using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.FullTextSearch;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IArchiveDocumentService
    {
        SearchArchiveDocumentResultDto Search(SearchArchiveDocumentDto dto);
        PagingResult<GetListFullTextDocumentDto> SearchFullText(FindPagingArchiveFullTextDto dto);
        List<string> Suggest(string? keyword);
        List<ViewArchiveFilterFieldDto> FindFilterFields(FindArchiveFilterFieldDto dto);
        List<ViewArchiveDocumentTypeDto> FindDocumentTypes();
        List<ViewDocumentVersionDto> FindDocumentVersions(int documentId);
        ViewDocumentVersionFileUrlDto FindVersionFileUrl(int versionId);
    }
}
