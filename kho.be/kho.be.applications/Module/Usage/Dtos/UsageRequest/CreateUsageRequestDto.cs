using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    // Giỏ ở FE gửi lên một lần: phiếu đọc chọn hồ sơ, phiếu sao chọn văn bản (kèm khoảng trang, định dạng, hình thức)
    public class CreateUsageRequestDto
    {
        public int Kind { get; set; }
        public string? Purpose { get; set; }
        public string? ResearchTopic { get; set; }
        public int DeliveryMethod { get; set; }
        public string? DeliveryAddress { get; set; }
        public IFormFile? Evidence { get; set; }
        public List<CreateUsageRequestItemDto> Items { get; set; } = [];
    }

    public class CreateUsageRequestItemDto
    {
        public int? DossierId { get; set; }
        public int? DocumentId { get; set; }
        public int? FromPage { get; set; }
        public int? ToPage { get; set; }
        public int? CopyFormat { get; set; }
        public int? AuthType { get; set; }
    }
}
