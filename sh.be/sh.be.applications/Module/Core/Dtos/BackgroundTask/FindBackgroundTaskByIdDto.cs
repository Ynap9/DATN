namespace sh.be.applications.Module.Core.Dtos.BackgroundTask
{
    public class FindBackgroundTaskByIdDto : ViewBackgroundTaskDto
    {
        public string ParametersJson { get; set; } = String.Empty;
        public string? ResultJson { get; set; }
        // Chỉ trả cho Admin, người khác null
        public string? ErrorDetail { get; set; }
        public DateTime? HeartbeatDate { get; set; }
    }
}
