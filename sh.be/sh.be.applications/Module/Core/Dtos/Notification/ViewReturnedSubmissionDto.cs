namespace sh.be.applications.Module.Core.Dtos.Notification
{
    // Văn bản trong thông báo QA trả lại, đọc lại từ lượt QA Không đạt mới nhất
    public class ViewReturnedSubmissionDto
    {
        public int SubmissionId { get; set; }
        public string FileName { get; set; } = String.Empty;
        public string Box { get; set; } = String.Empty;
        public string ProfileRange { get; set; } = String.Empty;
        public string? Reason { get; set; }
        public List<string> FieldNames { get; set; } = [];
        public DateTime? ReturnedDate { get; set; }
    }
}
