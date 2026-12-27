namespace kho.be.applications.Base.Dtos.Search
{
    // Điều kiện tìm trang văn bản, kết quả gộp theo văn bản
    public class SearchPageQueryDto
    {
        public string Keyword { get; set; } = String.Empty;
        public int Skip { get; set; }
        public int Take { get; set; }
        public int? FondsId { get; set; }
        // null là mọi nhóm
        public List<int>? GroupIds { get; set; }
        public int? DocumentTypeId { get; set; }
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        // null là cán bộ: thấy mọi hồ sơ đang lưu, không xét công bố
        public SearchReaderScopeDto? Reader { get; set; }
    }
}
