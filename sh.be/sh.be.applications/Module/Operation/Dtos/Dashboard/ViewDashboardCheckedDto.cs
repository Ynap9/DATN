namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class ViewDashboardCheckedDto
    {
        public int Total { get; set; }
        public decimal? DeltaPercent { get; set; }
        public int WorkingDays { get; set; }
        public List<GetListDashboardCheckedDayDto> Days { get; set; } = new();
    }
}
