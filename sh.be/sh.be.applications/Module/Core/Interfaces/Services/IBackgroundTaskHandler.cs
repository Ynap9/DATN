using sh.be.domain.Module.Core.Entities;

namespace sh.be.applications.Module.Core.Interfaces.Services
{
    // Xử lý một Kind tác vụ nền, đăng ký keyed DI theo Kind; job chung đọc tác vụ rồi gọi handler đúng Kind
    public interface IBackgroundTaskHandler
    {
        // Queue Hangfire chạy Kind này
        string Queue { get; }

        // Type thông báo (NotificationConst) gửi người tạo khi tác vụ Thành công / Lỗi
        string SucceededNotificationType { get; }
        string FailedNotificationType { get; }

        // Chạy tác vụ (chỉ đọc backgroundTask, không tự lưu); giá trị trả về được ghi thành ResultJson
        Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress);
    }
}
