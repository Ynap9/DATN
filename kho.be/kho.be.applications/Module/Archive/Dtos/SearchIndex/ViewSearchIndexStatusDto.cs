namespace kho.be.applications.Module.Archive.Dtos.SearchIndex
{
    public class ViewSearchIndexStatusDto
    {
        // SearchIndexConst.STATE_*
        public int State { get; set; }
        // Trống khi không đọc được chỉ mục
        public int? DossierCount { get; set; }
        public int? PageCount { get; set; }
        public int WaitingDossierCount { get; set; }
        // Hàng đợi ngừng chạy từ lúc này; null là bình thường
        public DateTime? BlockedSince { get; set; }
        // Trang không có chữ hoặc chữ hỏng
        public int OcrPageCount { get; set; }
        // Lượt dựng lại gần nhất, chưa có thì null
        public ViewSearchRebuildDto? Rebuild { get; set; }
    }

    public class ViewSearchRebuildDto
    {
        public int BackgroundTaskId { get; set; }
        // BackgroundTaskConst.STATUS_*
        public int Status { get; set; }
        public int Progress { get; set; }
        public string? ProgressText { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
    }
}
