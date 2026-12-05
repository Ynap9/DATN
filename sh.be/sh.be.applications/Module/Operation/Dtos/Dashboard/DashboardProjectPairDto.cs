namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class DashboardProjectPairDto
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; } = String.Empty;
        public int DocumentTypeId { get; set; }
        public bool IsQaEnabled { get; set; }
    }
}
