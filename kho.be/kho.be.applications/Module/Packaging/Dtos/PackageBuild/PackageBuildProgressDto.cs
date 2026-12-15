namespace kho.be.applications.Module.Packaging.Dtos.PackageBuild
{
    public class PackageBuildProgressDto
    {
        public int Id { get; set; }
        public string? BuildStatus { get; set; }
        public int BuildTotal { get; set; }
        public int BuildDone { get; set; }
        public string? BuildFailReason { get; set; }
        // Tác vụ nền đang giữ khoá của phiên (kiểm hoặc dựng), không có tác vụ chạy thì null; FE dùng để nghe BackgroundTaskUpdated
        public int? BackgroundTaskId { get; set; }
        // Trạng thái tác vụ đó (BackgroundTaskConst.STATUS_*), null khi không có tác vụ; FE hiện "Đang chờ" / "Đang thử lại" ngay lúc mở màn
        public int? BackgroundTaskStatus { get; set; }
    }
}
