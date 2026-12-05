using sh.be.applications.Module.Construction.Dtos.Submission;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDataDashboardDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public ViewDashboardLatestDto? Latest { get; set; }
        public ViewDashboardToCheckDto ToCheck { get; set; } = new();
        public ViewDashboardCheckedDto Checked { get; set; } = new();
        public ViewDashboardStaffMoneyDto Money { get; set; } = new();
        public ViewDashboardDocumentsDto Documents { get; set; } = new();
        public List<GetListWrongFieldCountDto> TopWrongFields { get; set; } = new();
        public ViewDataDashboardAlertsDto Alerts { get; set; } = new();
    }
}
