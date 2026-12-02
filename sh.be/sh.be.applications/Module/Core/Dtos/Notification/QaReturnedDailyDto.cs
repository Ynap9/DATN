namespace sh.be.applications.Module.Core.Dtos.Notification
{
    // Một dòng tổng hợp QA trả lại trong ngày: số văn bản của một dự án mà Leader được phân
    public class QaReturnedDailyDto
    {
        public string LeaderUserId { get; set; } = String.Empty;
        public string ProjectName { get; set; } = String.Empty;
        public int SubmissionCount { get; set; }
    }
}
