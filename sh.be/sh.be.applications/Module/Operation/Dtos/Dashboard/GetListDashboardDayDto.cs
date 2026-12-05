namespace sh.be.applications.Module.Operation.Dtos.Dashboard
{
    public class GetListDashboardDayDto
    {
        public DateTime Date { get; set; }
        public int CheckedCount { get; set; }
        public int QaPassedCount { get; set; }
        public int FirstReviewCount { get; set; }
        public int FirstPassCount { get; set; }
        public int? CumulativeChecked { get; set; }
        public int? CumulativeQaPassed { get; set; }
    }
}
