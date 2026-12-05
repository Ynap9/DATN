using sh.be.applications.Module.Construction.Dtos.Submission;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewQaDashboardDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public ViewDashboardLatestDto? Latest { get; set; }
        public ViewDashboardWaitingDto Waiting { get; set; } = new();
        public ViewDashboardReviewsDto Reviews { get; set; } = new();
        public ViewDashboardStaffMoneyDto Money { get; set; } = new();
        public List<GetListWrongFieldCountDto> TopWrongFields { get; set; } = new();
        public ViewQaDashboardAlertsDto Alerts { get; set; } = new();
    }
}
