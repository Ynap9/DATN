using kho.be.applications.Module.Archive.Dtos.ArchiveDocument;
using kho.be.applications.Module.Archive.Dtos.ArchiveDossier;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveEdit
{
    // Giá trị dạng như EAD: ngày dd/MM/yyyy, số nguyên, mã "01"; rỗng là bỏ giá trị
    public class UpdateArchiveDossierDto
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        // Chỉ gói tài liệu có nguồn nộp
        public string? Source { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string? Language { get; set; }
        public string? Keyword { get; set; }
        public string? NumberOfPaper { get; set; }
        public string? Maintenance { get; set; }
        public string? Mode { get; set; }
        public string? Format { get; set; }
        public string? InforSign { get; set; }
        public string? ConfidenceLevel { get; set; }
        public string? PaperFileCode { get; set; }
        public string? Description { get; set; }
        public string? Reason { get; set; }
    }
}
