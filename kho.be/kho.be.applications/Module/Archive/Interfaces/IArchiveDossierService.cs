using kho.be.domain.Module.Archive.Entities;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IArchiveDossierService
    {
        FindArchiveDuplicateDto FindDuplicate(int dossierId);
        Task Decide(int dossierId, DecideArchiveDuplicateDto dto);
        void ApplySuffixFileCode(ArchiveDossier dossier, string reason, string userId, DateTime now);
        ArchiveDossier? ReplaceOldDossier(ArchiveDossier newDossier, string reason, string userId, DateTime now);
        Task NotifyDisposalReviewAsync(ArchiveDossier oldDossier, string actorUserId);
        List<string> FindDuplicateHandlerUserIds();
        ViewArchiveTreeDto FindTree();
        PagingResult<GetListArchiveDossierDto> FindPaging(FindPagingArchiveDossierDto dto);
        FindArchiveDossierByIdDto FindById(int id);
        PagingResult<GetListArchiveDossierDocumentDto> FindDocuments(int dossierId, FindPagingArchiveDossierDocumentDto dto);
        ViewArchiveFileUrlDto FindDocumentFileUrl(int documentId);
        ViewArchiveFileUrlDto FindAipUrl(int dossierId);
    }
}
