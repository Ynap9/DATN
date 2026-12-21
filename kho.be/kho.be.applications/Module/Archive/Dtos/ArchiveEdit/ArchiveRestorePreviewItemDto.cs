using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveEdit
{
    public class ArchiveRestorePreviewItemDto
    {
        public string Field { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public string? Current { get; set; }
        public string? AfterRestore { get; set; }
    }
}
