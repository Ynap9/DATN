using sh.be.applications.Module.Construction.Dtos.Submission;

namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewLeaderDashboardDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public List<GetListDashboardProjectDto> Projects { get; set; } = new();
        public ViewDashboardDocumentsDto Documents { get; set; } = new();
        public ViewDashboardProgressDto Progress { get; set; } = new();
        public List<GetListDashboardDayDto> Days { get; set; } = new();
        public ViewDashboardFirstPassDto FirstPass { get; set; } = new();
        public ViewDashboardLeaderMoneyDto Money { get; set; } = new();
        public List<GetListDashboardMemberDto> Members { get; set; } = new();
        public List<GetListWrongFieldCountDto> TopWrongFields { get; set; } = new();
        public ViewLeaderDashboardAlertsDto Alerts { get; set; } = new();
    }
}
