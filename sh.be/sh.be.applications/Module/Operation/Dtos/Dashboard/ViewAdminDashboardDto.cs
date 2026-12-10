namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewAdminDashboardDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public ViewDashboardDocumentsDto Documents { get; set; } = new();
        public ViewDashboardProgressDto Progress { get; set; } = new();
        public List<GetListDashboardDayDto> Days { get; set; } = new();
        public ViewDashboardFirstPassDto FirstPass { get; set; } = new();
        public ViewDashboardAdminMoneyDto Money { get; set; } = new();
        public List<GetListDashboardEntryUserDto> TopEntryUsers { get; set; } = new();
        public ViewAdminDashboardAlertsDto Alerts { get; set; } = new();
        public ViewDashboardAiTokensDto AiTokens { get; set; } = new();
    }
}
