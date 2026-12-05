namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListDashboardReviewDayDto
    {
        public DateTime Date { get; set; }
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
    }
}
