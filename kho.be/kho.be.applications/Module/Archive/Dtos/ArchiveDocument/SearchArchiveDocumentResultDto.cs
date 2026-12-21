using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDocument
{
    public class SearchArchiveDocumentResultDto
    {
        public List<ArchiveDocumentColumnDto> Columns { get; set; } = [];
        public List<ArchiveDocumentRowDto> Rows { get; set; } = [];
        public int TotalItems { get; set; }
    }

    public class ArchiveDocumentColumnDto
    {
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
    }

    public class ArchiveDocumentRowDto
    {
        public int Id { get; set; }
        public int DossierId { get; set; }
        public Dictionary<string, string?> Values { get; set; } = [];
    }

}
