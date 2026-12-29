namespace kho.be.applications.Module.Core.Dtos.Dashboard
{
    // Hồ sơ vào kho trong kỳ theo ngày, phông và loại
    public class DashboardReceivedCountDto
    {
        public DateTime Date { get; set; }
        public int FondsId { get; set; }
        public int Kind { get; set; }
        public int Count { get; set; }
    }
}
