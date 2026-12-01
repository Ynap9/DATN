namespace sh.be.applications.Base.Dtos.BackgroundJob
{
    public class RecurringJobInfoDto
    {
        public string Id { get; set; } = String.Empty;
        public string Cron { get; set; } = String.Empty;
        public string? TimeZoneId { get; set; }
        public DateTime? NextExecution { get; set; }
        public DateTime? LastExecution { get; set; }
        public string? LastJobId { get; set; }
        public string? LastJobState { get; set; }
        public string? Error { get; set; }
        // Số lần Hangfire đã lên lịch thử lại LastJobId; null = chưa thử lại hoặc đọc lỗi (Task 78.3)
        public int? RetryCount { get; set; }
        // Lý do lỗi của lần Failed gần nhất, chỉ khi là UserFriendlyException như FindJob; lỗi hệ thống → null
        public string? LastFailedReason { get; set; }
    }
}
