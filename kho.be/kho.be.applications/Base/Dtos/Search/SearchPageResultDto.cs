namespace kho.be.applications.Base.Dtos.Search
{
    public class SearchPageResultDto
    {
        // Số văn bản khớp
        public int Total { get; set; }
        public List<SearchDocumentHitDto> Documents { get; set; } = [];
    }

    public class SearchDocumentHitDto
    {
        public int DocumentId { get; set; }
        // Khớp ở đặc tả, không chỉ ở chữ của tài liệu
        public bool MatchedMetadata { get; set; }
        // Đã mã hoá HTML, từ khớp nằm trong thẻ mark; null khi trích yếu không khớp
        public string? SubjectHighlight { get; set; }
        public List<SearchPageHitDto> Pages { get; set; } = [];
    }

    public class SearchPageHitDto
    {
        public int PageNumber { get; set; }
        // Đã mã hoá HTML, từ khớp nằm trong thẻ mark
        public string Highlight { get; set; } = String.Empty;
    }
}
