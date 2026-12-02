namespace sh.be.applications.Module.Core.Dtos.Notification
{
    // Nội dung PayloadJson; chỉ giữ id, chi tiết đọc lại từ bảng gốc khi xem
    public class NotificationPayloadDto
    {
        public List<int> SubmissionIds { get; set; } = [];
    }
}
