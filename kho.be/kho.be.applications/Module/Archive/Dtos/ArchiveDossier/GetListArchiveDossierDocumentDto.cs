using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDossier
{
    public class GetListArchiveDossierDocumentDto
    {
        public int Id { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string? Subject { get; set; }
        public string? IssuedDate { get; set; }
        public string? NumberOfPage { get; set; }
        public string FileName { get; set; } = String.Empty;
        public long FileSize { get; set; }
        public string Sha256 { get; set; } = String.Empty;
        public string? Warning { get; set; }
    }
}
