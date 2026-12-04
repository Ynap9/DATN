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

        // Vai trò thành viên đang hoạt động của cặp nhận thêm thông báo Thành công / Lỗi (ngoài người tạo)
        List<string> NotifiedMemberRoles => [];

        // true: mọi Admin nhận cả thông báo Thành công (mặc định chỉ nhận Lỗi)
        bool NotifiesAdminsOnSuccess => false;

        // true: handler tự chốt Thành công trong transaction ghi dữ liệu của nó (IBackgroundTaskService.SucceedInTransactionAsync),
        // job chung chỉ đọc lại tác vụ, không ghi Thành công lần nữa
        bool SucceedsInOwnTransaction => false;

        // Chạy tác vụ (chỉ đọc backgroundTask, không tự lưu); giá trị trả về được ghi thành ResultJson
        Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress);

        // Gọi khi tác vụ bắt đầu một lần chạy (isRunning = true) và khi chốt Thành công / Lỗi (false); hẹn thử lại không gọi
        Task OnRunningChangedAsync(BackgroundTask backgroundTask, bool isRunning) => Task.CompletedTask;
    }
}
