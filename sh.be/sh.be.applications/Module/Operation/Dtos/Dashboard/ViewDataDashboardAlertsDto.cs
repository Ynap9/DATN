namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDataDashboardAlertsDto
    {
        public ViewDashboardReturnedTwiceDto ReturnedTwice { get; set; } = new();
        public ViewDashboardPairCountDto Returned { get; set; } = new();
        public ViewDashboardWarningDto WarningProjects { get; set; } = new();
    }
}
