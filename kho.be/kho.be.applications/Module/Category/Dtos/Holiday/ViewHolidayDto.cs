namespace kho.be.applications.Module.Category.Dtos.Holiday
{
    public class ViewHolidayDto
    {
        public int Id { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int DayCount { get; set; }
        public string Name { get; set; } = String.Empty;
        public int Kind { get; set; }
        public int Source { get; set; }
        public int? HolidayRuleId { get; set; }
    }
}
