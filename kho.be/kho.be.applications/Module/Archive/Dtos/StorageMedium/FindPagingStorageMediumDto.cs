using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Dtos.StorageMedium
{
    public class FindPagingStorageMediumDto : BaseRequestPagingDto
    {
        public int? Type { get; set; }
        public int? Status { get; set; }
        // StorageMediumConst.DEADLINE_*: chỉ lấy phương tiện Đang dùng sắp tới hạn hoặc đã quá hạn chuyển đổi
        public int? Deadline { get; set; }
    }
}
