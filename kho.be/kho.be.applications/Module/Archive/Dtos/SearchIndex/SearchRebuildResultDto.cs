namespace kho.be.applications.Module.Archive.Dtos.SearchIndex
{
    // Lưu ở ResultJson của tác vụ nền
    public class SearchRebuildResultDto
    {
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        // Hồ sơ không đọc được tệp, đã vào hàng đợi để thử lại
        public int ErrorCount { get; set; }
    }
}
