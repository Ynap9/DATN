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
}
