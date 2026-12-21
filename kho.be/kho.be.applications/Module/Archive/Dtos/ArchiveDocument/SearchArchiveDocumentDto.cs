using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.ArchiveDocument
{
    public class SearchArchiveDocumentDto
    {
        public int? FondsId { get; set; }
        public int? GroupId { get; set; }
        public int? DocumentTypeId { get; set; }
        public string? Keyword { get; set; }
        public List<ArchiveDocumentConditionDto> Conditions { get; set; } = [];
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
    }

    public class ArchiveDocumentConditionDto
    {
        public string FieldCode { get; set; } = String.Empty;
        public string Operator { get; set; } = String.Empty;
        public string? Value { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
    }

}
