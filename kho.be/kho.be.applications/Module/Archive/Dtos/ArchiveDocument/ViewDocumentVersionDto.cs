using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDocument
{
    public class ViewDocumentVersionDto
    {
        // null ở dòng hiện hành (xem bằng API mở văn bản)
        public int? VersionId { get; set; }
        public int VersionNo { get; set; }
        public bool IsCurrent { get; set; }
        public int? Reason { get; set; }
        public string? ReasonName { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedByName { get; set; }
        public long FileSize { get; set; }
        public string Sha256 { get; set; } = String.Empty;
    }

}
