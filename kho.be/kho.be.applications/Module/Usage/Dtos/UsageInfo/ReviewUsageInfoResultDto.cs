using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageInfo
{
    // Đồng ý mà còn hồ sơ có điều kiện chưa trình thì hệ thống trình QLNN trước, phiếu chưa sang Đang xử lý
    public class ReviewUsageInfoResultDto
    {
        public int Status { get; set; }
        public int StateSubmittedCount { get; set; }
    }
}
