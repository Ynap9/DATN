namespace kho.be.applications.Module.Core.Dtos.Dashboard
{
    // Hồ sơ vào kho trong kỳ theo phông và loại
    public class DashboardReceivedCountDto
    {
        public int FondsId { get; set; }
        public int Kind { get; set; }
        public int Count { get; set; }
    }
}
