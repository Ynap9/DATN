namespace kho.be.applications.Module.Category.Dtos.Holiday
{
    public class ViewHolidayYearDto
    {
        public int Year { get; set; }
        // null: năm chưa có lịch
        public int? Status { get; set; }
        public DateTime? GeneratedDate { get; set; }
        public string? ConfirmedByName { get; set; }
        public DateTime? ConfirmedDate { get; set; }
        public List<ViewHolidayDto> Items { get; set; } = [];
    }
}
