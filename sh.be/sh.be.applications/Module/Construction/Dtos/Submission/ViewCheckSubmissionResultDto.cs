namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class ViewCheckSubmissionResultDto
    {
        public int SubmissionId { get; set; }
        public int StatusCheck { get; set; }
        public int StatusQa { get; set; }
        public int ChangedDataCount { get; set; }
        public int LogId { get; set; }
        // Mốc mới sau khi lưu để màn hình lưu tiếp không phải tải lại chi tiết
        public DateTime? VersionDate { get; set; }
    }
}
