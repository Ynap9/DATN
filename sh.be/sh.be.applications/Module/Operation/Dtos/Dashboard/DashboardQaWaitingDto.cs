namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class DashboardQaWaitingDto
    {
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public int Count { get; set; }
        public int RecheckedCount { get; set; }
    }
}
