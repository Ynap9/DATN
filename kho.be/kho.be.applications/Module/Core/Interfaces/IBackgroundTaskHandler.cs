using kho.be.domain.Module.Core.Entities;

namespace kho.be.applications.Module.Core.Interfaces
{
    // Xử lý một Kind tác vụ nền, đăng ký keyed DI theo Kind; job chung đọc tác vụ rồi gọi handler đúng Kind
    public interface IBackgroundTaskHandler
    {
        // Queue Hangfire chạy Kind này
        string Queue { get; }
        // Type thông báo (NotificationConst) gửi người tạo khi tác vụ Thành công / Lỗi
        string SucceededNotificationType { get; }
        string FailedNotificationType { get; }
        // true: mọi quản trị nhận cả thông báo Thành công (mặc định chỉ nhận Lỗi)
        bool NotifiesAdminsOnSuccess => false;
        // true: handler tự chốt Thành công trong transaction ghi dữ liệu của nó (IBackgroundTaskService.SucceedInTransaction),
        // job chung chỉ đọc lại tác vụ, không ghi Thành công lần nữa
        bool SucceedsInOwnTransaction => false;
        // Chạy tác vụ (chỉ đọc backgroundTask, không tự lưu); giá trị trả về được ghi thành ResultJson
        Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress);
        // Gọi khi tác vụ đã chốt Thành công / Lỗi (kể cả watchdog chốt Lỗi), để handler đưa dữ liệu nghiệp vụ còn dở về trạng thái cuối
        Task OnFinishedAsync(BackgroundTask backgroundTask) => Task.CompletedTask;
    }
}
