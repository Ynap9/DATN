namespace sh.be.applications.Module.Core.Dtos.BackgroundTask
{
    public class ViewBackgroundTaskDto
    {
        public int Id { get; set; }
        public string Kind { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public int Status { get; set; }
        public int? ProjectId { get; set; }
        public string? ProjectName { get; set; }
        public int? DocumentTypeId { get; set; }
        public string? DocumentTypeName { get; set; }
        public string CreatedByUserId { get; set; } = String.Empty;
        public string? CreatedByFullName { get; set; }
        public int Attempt { get; set; }
        public int MaxAttempts { get; set; }
        public int Progress { get; set; }
        public string? ProgressText { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
    }
}
