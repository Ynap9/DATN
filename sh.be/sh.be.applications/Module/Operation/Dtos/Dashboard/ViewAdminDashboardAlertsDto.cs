namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewAdminDashboardAlertsDto
    {
        public ViewDashboardOverdueDto OverdueProjects { get; set; } = new();
        public ViewDashboardWarningDto WarningProjects { get; set; } = new();
        public int FailedTasksToday { get; set; }
        public int PoolDocuments { get; set; }
    }
}
