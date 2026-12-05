namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDashboardLatestDto
    {
        public int SubmissionId { get; set; }
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public string FileName { get; set; } = String.Empty;
        public string Box { get; set; } = String.Empty;
        public string ProfileRange { get; set; } = String.Empty;
        public DateTime? WorkedDate { get; set; }
    }
}
