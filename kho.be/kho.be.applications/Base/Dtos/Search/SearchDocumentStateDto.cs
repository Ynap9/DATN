namespace kho.be.applications.Base.Dtos.Search
{
    // Một văn bản đang có trong chỉ mục, để so với DB
    public class SearchDocumentStateDto
    {
        // Lấy từ một trang bất kỳ, không kèm chữ của trang: các trang của văn bản giống nhau ở phần còn lại
        public SearchPageDto Page { get; set; } = new();
        public int PageCount { get; set; }
    }
}
