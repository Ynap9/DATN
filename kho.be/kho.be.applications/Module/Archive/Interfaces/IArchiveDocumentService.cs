using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IArchiveDocumentService
    {
        SearchArchiveDocumentResultDto Search(SearchArchiveDocumentDto dto);
        List<ViewArchiveFilterFieldDto> FindFilterFields(FindArchiveFilterFieldDto dto);
        List<ViewArchiveDocumentTypeDto> FindDocumentTypes();
        List<ViewDocumentVersionDto> FindDocumentVersions(int documentId);
        ViewDocumentVersionFileUrlDto FindVersionFileUrl(int versionId);
    }
}
