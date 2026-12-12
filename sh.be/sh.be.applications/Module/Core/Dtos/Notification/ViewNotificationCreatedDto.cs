namespace sh.be.applications.Module.Core.Dtos.Notification
{
    // Dữ liệu sự kiện SignalR NotificationCreated
    public class ViewNotificationCreatedDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string Body { get; set; } = String.Empty;
        public int? ProjectId { get; set; }
        public int? DocumentTypeId { get; set; }
        // Chỉ có ở dòng của Admin / SuperAdmin khi tác vụ nền lỗi
        public int? BackgroundTaskId { get; set; }
        // Chỉ tin chấm mẫu chốt phiếu: luôn false vì chỉ phiếu trượt gửi tin; tin khác null
        public bool? IsPassed { get; set; }
        public DateTime CreatedDate { get; set; }
        public int UnreadCount { get; set; }
    }
}
