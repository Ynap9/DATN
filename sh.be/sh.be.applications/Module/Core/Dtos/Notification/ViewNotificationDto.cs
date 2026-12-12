namespace sh.be.applications.Module.Core.Dtos.Notification
{
    public class ViewNotificationDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string Body { get; set; } = String.Empty;
        public int? ProjectId { get; set; }
        public string? ProjectName { get; set; }
        public int? DocumentTypeId { get; set; }
        public string? DocumentTypeName { get; set; }
        // Chỉ có ở dòng của Admin
        public int? BackgroundTaskId { get; set; }
        // Chỉ tin chấm mẫu chốt phiếu: false trượt, true chỉ có ở tin đạt đã lưu trước khi ngừng gửi; tin khác null
        public bool? IsPassed { get; set; }
        public int GroupCount { get; set; }
        public bool IsRead { get; set; }
        public DateTime? ReadDate { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
