namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDashboardReviewsDto
    {
        public int Total { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }
        public decimal? PassRate { get; set; }
        public decimal? DeltaPercent { get; set; }
        public List<GetListDashboardReviewDayDto> Days { get; set; } = new();
    }
}
