namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewLeaderDashboardAlertsDto
    {
        public int PoolDocuments { get; set; }
        public int UnassignedDocuments { get; set; }
        public ViewDashboardWarningDto WarningProjects { get; set; } = new();
        public int ReturnedHeld { get; set; }
    }
}
