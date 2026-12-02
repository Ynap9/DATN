namespace sh.be.applications.Module.Core.Interfaces.Services
{
    // Handler báo tiến độ tác vụ đang chạy (gọi tuần tự, không song song)
    public interface IBackgroundTaskProgress
    {
        Task ReportAsync(int percent, string? text);
    }
}
