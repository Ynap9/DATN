namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public class PackageSessionProgressDto
    {
        public int Id { get; set; }
        public string Status { get; set; } = String.Empty;
        public int TotalDocument { get; set; }
        public int DoneDocument { get; set; }
        public int ErrorDocument { get; set; }
        public int WarningDocument { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        public string? FailReason { get; set; }
        // Tác vụ nền đang giữ khoá của phiên (kiểm hoặc dựng), không có tác vụ chạy thì null; FE dùng để nghe BackgroundTaskUpdated
        public int? BackgroundTaskId { get; set; }
        // Trạng thái tác vụ đó (BackgroundTaskConst.STATUS_*), null khi không có tác vụ; FE hiện "Đang chờ" / "Đang thử lại" ngay lúc mở màn
        public int? BackgroundTaskStatus { get; set; }
    }
}
