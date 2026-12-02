namespace sh.be.applications.Module.Core.Dtos.BackgroundTask
{
    // Dữ liệu sự kiện SignalR BackgroundTaskUpdated; không mang ErrorDetail
    public class ViewBackgroundTaskUpdatedDto
    {
        public int Id { get; set; }
        public string Kind { get; set; } = String.Empty;
        public int Status { get; set; }
        public int Progress { get; set; }
        public string? ProgressText { get; set; }
        public int? ProjectId { get; set; }
        public int? DocumentTypeId { get; set; }
    }
}
