using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class ViewArchiveFileUrlDto
    {
        public string Url { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
