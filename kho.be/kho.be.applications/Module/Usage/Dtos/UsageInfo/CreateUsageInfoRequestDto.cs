using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageInfo
{
    // Phiếu cung cấp thông tin (TT05 Đ45): hình thức, chủ đề, mục đích, cách nhận; danh mục chọn trường tin; hồ sơ liên quan tuỳ chọn
    public class CreateUsageInfoRequestDto
    {
        public int InfoForm { get; set; }
        public string? Topic { get; set; }
        public string? Description { get; set; }
        public string? Purpose { get; set; }
        public int DeliveryMethod { get; set; }
        public string? DeliveryAddress { get; set; }
        public List<string> CatalogFields { get; set; } = [];
        public List<int> DossierIds { get; set; } = [];
    }
}
