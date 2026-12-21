namespace kho.be.applications.Module.Core.Dtos.Dashboard
{
    // Dòng có hạn và lần trả lời đầu tiên, để tính tỷ lệ đúng hạn ở SQL
    public class DashboardDeadlineRowDto
    {
        public int Id { get; set; }
        public DateTime Deadline { get; set; }
    }
}
