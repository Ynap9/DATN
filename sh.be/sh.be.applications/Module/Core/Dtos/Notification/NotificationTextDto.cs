namespace sh.be.applications.Module.Core.Dtos.Notification
{
    // Dữ liệu dựng câu thông báo
    public class NotificationTextDto
    {
        // "Dự án · Loại văn bản", rỗng khi không gắn cặp
        public string PairName { get; set; } = String.Empty;
        public string? ActorName { get; set; }
        public string? ErrorMessage { get; set; }
        public int SubmissionCount { get; set; }
        public List<NotificationProjectCountDto> ProjectCounts { get; set; } = [];
    }
}
