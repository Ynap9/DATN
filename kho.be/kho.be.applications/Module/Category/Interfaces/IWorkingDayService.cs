namespace kho.be.applications.Module.Category.Interfaces
{
    public interface IWorkingDayService
    {
        bool IsWorkingDay(DateTime date);
        DateTime AddWorkingDays(DateTime date, int days);
        int CountWorkingDays(DateTime fromDate, DateTime toDate);
    }
}
