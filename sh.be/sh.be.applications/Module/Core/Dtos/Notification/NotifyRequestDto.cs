namespace sh.be.applications.Module.Core.Dtos.Notification
{
    // Yêu cầu phát thông báo; người nhận = UserIds + thành viên đang hoạt động của cặp có vai trò trong MemberRoles
    public class NotifyRequestDto
    {
        public string Type { get; set; } = String.Empty;
        public int? ProjectId { get; set; }
        public int? DocumentTypeId { get; set; }
        // Chỉ ghi vào dòng của Admin để mở chi tiết kỹ thuật
        public int? BackgroundTaskId { get; set; }
        public List<string> UserIds { get; set; } = [];
        public List<string> MemberRoles { get; set; } = [];
        // Thêm mọi Admin / SuperAdmin vào người nhận
        public bool IncludeAdmins { get; set; }
        public string? ActorUserId { get; set; }
        public string? ErrorMessage { get; set; }
        public List<int> SubmissionIds { get; set; } = [];
        public List<NotificationProjectCountDto> ProjectCounts { get; set; } = [];
    }
}
