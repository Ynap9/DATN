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

    public class FindArchiveFilterFieldDto
    {
        [FromQuery(Name = "documentTypeId")]
        public int? DocumentTypeId { get; set; }
    }

    public class ViewArchiveFilterFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public string? CodeGroup { get; set; }
        // Mã của nhóm mã để chọn giá trị; trường không phải danh mục thì rỗng
        public List<ArchiveFilterCodeDto> Codes { get; set; } = [];
    }

    public class ArchiveFilterCodeDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
    }

    public class ViewArchiveDocumentTypeDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
    }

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

    public class ViewDocumentVersionFileUrlDto
    {
        public string Url { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }

}
