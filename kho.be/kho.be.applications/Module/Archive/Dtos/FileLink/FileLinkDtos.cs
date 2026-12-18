namespace kho.be.applications.Module.Archive.Dtos.FileLink
{
    // Dấu ở tab Tài liệu: chỉ văn bản có tệp thuộc nhiều hồ sơ
    public class ViewDocumentFileFlagDto
    {
        public int DocumentId { get; set; }
        // Văn bản này là bản ở hồ sơ gốc
        public bool IsOriginal { get; set; }
        // Tệp đã có hồ sơ gốc
        public bool HasOriginal { get; set; }
    }

    public class ViewSharedFileDto
    {
        public string FileName { get; set; } = String.Empty;
        public string Sha256 { get; set; } = String.Empty;
        public List<ViewSharedFileItemDto> Items { get; set; } = [];
    }

    public class ViewSharedFileItemDto
    {
        public int DocumentId { get; set; }
        public int OrderNo { get; set; }
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string FondsCode { get; set; } = String.Empty;
        // Ngày hồ sơ vào kho
        public DateTime? ImportedDate { get; set; }
        public bool IsOriginal { get; set; }
    }

    public class SetOriginalDocumentDto
    {
        public int OriginalDocumentId { get; set; }
        public string? Reason { get; set; }
    }
}
