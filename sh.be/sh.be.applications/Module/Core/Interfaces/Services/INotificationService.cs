using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Core.Interfaces.Services
{
    public interface INotificationService
    {
        // Gọi SAU khi nghiệp vụ đã lưu; lỗi ghi thông báo chỉ ghi log, không ném ra
        Task NotifyAsync(NotifyRequestDto dto);
        Task<BaseResponsePagingDto<ViewNotificationDto>> FindMyPaging(FindPagingMyNotificationDto dto);
        Task<int> CountMyUnread();
        Task<int> MarkRead(int id);
        Task<int> MarkAllRead();
        Task<List<ViewReturnedSubmissionDto>> FindReturnedSubmissions(int id);
    }
}
