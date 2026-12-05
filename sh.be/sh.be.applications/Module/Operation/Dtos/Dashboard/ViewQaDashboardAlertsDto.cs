namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewQaDashboardAlertsDto
    {
        public int Rechecked { get; set; }
        public ViewDashboardWaitingAlertDto Waiting { get; set; } = new();
        public ViewDashboardWarningDto WarningProjects { get; set; } = new();
    }
}
