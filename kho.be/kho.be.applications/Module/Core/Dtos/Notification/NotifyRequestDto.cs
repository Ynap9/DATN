namespace kho.be.applications.Module.Core.Dtos.Notification
{
    // Yêu cầu phát thông báo; người nhận = UserIds (+ mọi quản trị khi IncludeAdmins)
    public class NotifyRequestDto
    {
        public string Type { get; set; } = String.Empty;
        public string? RefType { get; set; }
        public string? RefId { get; set; }
        // Chỉ ghi vào dòng của quản trị để mở chi tiết kỹ thuật
        public int? BackgroundTaskId { get; set; }
        public List<string> UserIds { get; set; } = [];
        // Thêm mọi SuperAdmin / Quản trị kho vào người nhận
        public bool IncludeAdmins { get; set; }
        public string? ActorUserId { get; set; }
        // Bỏ ActorUserId khỏi người nhận: người bấm không nhận tin về thao tác của chính mình
        public bool ExcludeActor { get; set; }
        // Tên việc hiện trong câu (vd. tiêu đề tác vụ nền)
        public string? SubjectName { get; set; }
        public string? ErrorMessage { get; set; }
        // Câu tự đặt cho Type chưa có mẫu trong NotificationTextBuilder
        public string? Title { get; set; }
        public string? Body { get; set; }
        public string? PayloadJson { get; set; }
    }
}
