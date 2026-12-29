namespace kho.be.applications.Module.Core.Dtos.Dashboard
{
    // Số lượng của một ngày theo loại; ngày không phát sinh thì không có dòng
    public class DashboardDayCountDto
    {
        public DateTime Date { get; set; }
        public int Kind { get; set; }
        public int Count { get; set; }
    }
}
