namespace kho.be.applications.Module.Core.Dtos.Notification
{
    // Dữ liệu dựng câu thông báo
    public class NotificationTextDto
    {
        public string? SubjectName { get; set; }
        public string? ActorName { get; set; }
        public string? ErrorMessage { get; set; }
        public string? Title { get; set; }
        public string? Body { get; set; }
    }
}
