namespace kho.be.applications.Module.Archive.Dtos.SearchIndex
{
    // Hồ sơ chưa đưa được lên máy chủ tìm kiếm
    public class ViewSearchIndexErrorDto
    {
        public int DossierId { get; set; }
        public string? FileCode { get; set; }
        public string? ErrorMessage { get; set; }
        public int Attempts { get; set; }
        // Trống khi đã tới lượt thử lại, tác vụ mỗi phút sẽ chạy
        public DateTime? LastAttemptDate { get; set; }
    }
}
