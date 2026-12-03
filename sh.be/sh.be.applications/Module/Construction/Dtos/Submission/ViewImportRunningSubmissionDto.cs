namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    // Cặp có đang import nền không (đang chờ / chạy / chờ thử lại); TaskId, StartedDate, Progress null khi không có
    public class ViewImportRunningSubmissionDto
    {
        public bool IsRunning { get; set; }
        public int? TaskId { get; set; }
        public DateTime? StartedDate { get; set; }
        public int? Progress { get; set; }
    }
}
