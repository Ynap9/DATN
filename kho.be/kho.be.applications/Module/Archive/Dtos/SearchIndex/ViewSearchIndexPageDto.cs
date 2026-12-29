namespace kho.be.applications.Module.Archive.Dtos.SearchIndex
{
    // Chữ của một trang văn bản đang lưu trong cơ sở dữ liệu để lập chỉ mục
    public class ViewSearchIndexPageDto
    {
        public long Id { get; set; }
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public int DocumentId { get; set; }
        public string DocId { get; set; } = String.Empty;
        public string? Subject { get; set; }
        public int PageNumber { get; set; }
        public string Text { get; set; } = String.Empty;
        // SearchIndexConst.TEXT_SOURCE_*
        public int Source { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
