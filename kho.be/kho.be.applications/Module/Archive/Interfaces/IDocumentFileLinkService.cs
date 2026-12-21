using kho.be.applications.Module.Archive.Dtos.FileLink;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IDocumentFileLinkService
    {
        List<ViewDocumentFileFlagDto> FindSharedFlags(int dossierId);
        ViewSharedFileDto FindShared(int documentId);
        void SetOriginal(int documentId, SetOriginalDocumentDto dto);
        void RemoveByOriginalDossier(int dossierId);
        void RemoveByDestroyed(int dossierId, int? documentId, string userId);
    }
}
