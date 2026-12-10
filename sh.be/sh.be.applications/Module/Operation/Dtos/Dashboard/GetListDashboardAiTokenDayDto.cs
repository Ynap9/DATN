namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListDashboardAiTokenDayDto
    {
        public DateTime Date { get; set; }
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public int Calls { get; set; }
    }
}
