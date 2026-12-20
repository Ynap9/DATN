namespace kho.be.applications.Module.Category.Dtos.Holiday
{
    // Ngày nghỉ và ngày làm bù của một năm
    public record WorkingDayYearCalendarDto(HashSet<DateTime> OffDates, HashSet<DateTime> WorkDates);
}
