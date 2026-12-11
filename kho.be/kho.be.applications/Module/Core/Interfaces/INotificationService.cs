using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Core.Interfaces
{
    public interface INotificationService
    {
        // Gọi SAU khi nghiệp vụ đã lưu; lỗi ghi thông báo chỉ ghi log, không ném ra
        Task NotifyAsync(NotifyRequestDto dto);
        PagingResult<ViewNotificationDto> FindMyPaging(FindPagingMyNotificationDto dto);
        int CountMyUnread();
        Task<int> MarkRead(int id);
        Task<int> MarkAllRead();
    }
}
