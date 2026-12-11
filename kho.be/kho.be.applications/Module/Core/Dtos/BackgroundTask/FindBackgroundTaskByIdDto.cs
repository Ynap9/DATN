namespace kho.be.applications.Module.Core.Dtos.BackgroundTask
{
    public class FindBackgroundTaskByIdDto : ViewBackgroundTaskDto
    {
        public string ParametersJson { get; set; } = String.Empty;
        public string? ResultJson { get; set; }
        // Mã job Hangfire của lượt chạy gần nhất
        public string? HangfireJobId { get; set; }
        // Chỉ trả cho quản trị, người khác null
        public string? ErrorDetail { get; set; }
        public DateTime? HeartbeatDate { get; set; }
    }
}
