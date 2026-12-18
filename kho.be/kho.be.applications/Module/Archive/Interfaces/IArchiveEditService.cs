using kho.be.applications.Module.Archive.Dtos.ArchiveEdit;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IArchiveEditService
    {
        void UpdateDossier(UpdateArchiveDossierDto dto);
        void UpdateDocument(UpdateArchiveDocumentDto dto);
        List<ViewArchiveEditLogDto> FindDossierEditLogs(int dossierId);
        List<ViewArchiveEditLogDto> FindDocumentEditLogs(int documentId);
        List<ArchiveRestorePreviewItemDto> PreviewRestore(int logId);
        void Restore(int logId, RestoreArchiveEditLogDto dto);
        ViewArchiveRebuildAipDto RebuildAip(int dossierId);
        FindArchiveDocumentForEditDto FindDocumentForEdit(int documentId);
        int MoveGroup(MoveArchiveDossierGroupDto dto);
    }
}
