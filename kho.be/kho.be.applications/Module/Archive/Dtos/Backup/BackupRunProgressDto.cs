using kho.be.applications.Module.Core.Interfaces;
using kho.be.shared.Constants.Archive;

namespace kho.be.applications.Module.Archive.Dtos.Backup
{
    // Tiến độ của lượt sao lưu: ghi nhịp sống lên lượt (tối đa mỗi 30 giây) và chuyển tiếp cho tác vụ nền nếu có
    public class BackupRunProgressDto : IBackgroundTaskProgress
    {
        private readonly Action _heartbeat;
        private readonly IBackgroundTaskProgress? _inner;
        private DateTime _lastHeartbeat = DateTime.MinValue;
        private int _lastPercent;
        private string? _lastText;

        public BackupRunProgressDto(Action heartbeat, IBackgroundTaskProgress? inner)
        {
            _heartbeat = heartbeat;
            _inner = inner;
        }

        public async Task ReportAsync(int percent, string? text)
        {
            _lastPercent = percent;
            _lastText = text;
            var now = DateTime.UtcNow;
            if (now - _lastHeartbeat >= TimeSpan.FromSeconds(BackupConst.HEARTBEAT_INTERVAL_SECONDS))
            {
                _heartbeat();
                _lastHeartbeat = now;
            }
            if (_inner != null)
            {
                await _inner.ReportAsync(percent, text);
            }
        }

        // Lệnh chạy lâu (BACKUP DATABASE, tải tệp lớn) không tự báo tiến độ: báo lại tiến độ cuối mỗi 30 giây để watchdog tác vụ nền (10 phút)
        // và khoá ghi (15 phút) không coi lượt đã chết. Lệnh không dùng DbContext của lượt nên báo song song được
        public async Task<T> KeepAliveAsync<T>(Task<T> work)
        {
            await KeepAliveAsync((Task)work);
            return await work;
        }

        public async Task KeepAliveAsync(Task work)
        {
            while (await Task.WhenAny(work, Task.Delay(TimeSpan.FromSeconds(BackupConst.HEARTBEAT_INTERVAL_SECONDS))) != work)
            {
                await ReportAsync(_lastPercent, _lastText);
            }
            await work;
        }
    }
}
