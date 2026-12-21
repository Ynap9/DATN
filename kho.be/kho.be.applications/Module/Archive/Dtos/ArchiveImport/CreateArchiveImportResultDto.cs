using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveImport
{
    public class CreateArchiveImportResultDto
    {
        public int AccessionId { get; set; }
        public int? BackgroundTaskId { get; set; }
    }
}
