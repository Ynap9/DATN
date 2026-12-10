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
        // Vai trò của người nhận trong cặp (Leader / Data / QA), null khi người nhận không phải thành viên cặp
        public string? MemberRole { get; set; }
        public int? DeadlineType { get; set; }
        public DateTime? EndedAt { get; set; }
        public int? DaysLeft { get; set; }
        // Phiếu chấm mẫu: người nhập giữ phiếu, số văn bản, số mẫu, số mẫu sai, kết quả, vòng sau
        public string? EntryUserName { get; set; }
        public int DocumentCount { get; set; }
        public int SampleSize { get; set; }
        public int FailedCount { get; set; }
        public bool IsPassed { get; set; }
        public bool IsNextRound { get; set; }
    }
}
