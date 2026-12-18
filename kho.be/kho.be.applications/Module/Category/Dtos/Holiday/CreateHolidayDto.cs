namespace kho.be.applications.Module.Category.Dtos.Holiday
{
    public class CreateHolidayDto
    {
        public int Year { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string Name { get; set; } = String.Empty;
        public int Kind { get; set; }
    }
}
