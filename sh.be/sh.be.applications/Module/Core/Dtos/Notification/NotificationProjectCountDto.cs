namespace sh.be.applications.Module.Core.Dtos.Notification
{
    // Số văn bản theo dự án, dùng cho câu tổng hợp
    public class NotificationProjectCountDto
    {
        public string ProjectName { get; set; } = String.Empty;
        public int SubmissionCount { get; set; }
    }
}
