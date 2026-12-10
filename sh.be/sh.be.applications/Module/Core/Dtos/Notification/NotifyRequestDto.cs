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
        // Vai trò của người nhận trong cặp khi nơi phát đã biết (người nhận có thể đang bị tắt); trống thì tra thành viên đang hoạt động
        public string? RecipientRole { get; set; }
        // Thêm mọi Admin / SuperAdmin vào người nhận
        public bool IncludeAdmins { get; set; }
        public string? ActorUserId { get; set; }
        // Bỏ ActorUserId khỏi người nhận: người bấm không nhận tin về thao tác của chính mình
        public bool ExcludeActor { get; set; }
        // Câu quản lý chỉ cho Admin / SuperAdmin và ActorUserId; Leader khác của cặp nhận câu như thành viên
        public bool IsManagerTextActorOnly { get; set; }
        public string? ErrorMessage { get; set; }
        // Loại báo hạn ở ProjectDeadlineConst
        public int? DeadlineType { get; set; }
        public DateTime? EndedAt { get; set; }
        public int? DaysLeft { get; set; }
        public List<int> SubmissionIds { get; set; } = [];
        // Phiếu chấm mẫu: người nhập giữ phiếu, số văn bản, số mẫu, số mẫu sai, kết quả, vòng sau
        public string? EntryUserName { get; set; }
        public int DocumentCount { get; set; }
        public int SampleSize { get; set; }
        public int FailedCount { get; set; }
        public bool IsPassed { get; set; }
        public bool IsNextRound { get; set; }
        public List<NotificationProjectCountDto> ProjectCounts { get; set; } = [];
    }
}
