namespace kho.be.applications.Module.Category.Dtos.Holiday
{
    public class ViewHolidayRuleDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = String.Empty;
        public int CalendarType { get; set; }
        public int Day { get; set; }
        public int Month { get; set; }
        public int DayCount { get; set; }
        public int FromYear { get; set; }
        public string? Note { get; set; }
        public bool IsActive { get; set; }
    }
}
