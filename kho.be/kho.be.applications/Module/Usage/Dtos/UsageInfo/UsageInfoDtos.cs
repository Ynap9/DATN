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

    public class ReviewUsageInfoRequestDto
    {
        public bool Agree { get; set; }
        public string? Reason { get; set; }
    }

    // Đồng ý mà còn hồ sơ có điều kiện chưa trình thì hệ thống trình QLNN trước, phiếu chưa sang Đang xử lý
    public class ReviewUsageInfoResultDto
    {
        public int Status { get; set; }
        public int StateSubmittedCount { get; set; }
    }

    // Lưu kết quả: thay tệp PDF, thêm / bỏ tệp kèm, ghi chỉ dẫn địa chỉ lưu trữ
    public class UploadUsageInfoResultDto
    {
        public IFormFile? File { get; set; }
        public List<IFormFile> Extras { get; set; } = [];
        public List<string> RemoveExtraObjectKeys { get; set; } = [];
        public string? Note { get; set; }
    }

    public class UsageInfoExtraFileDto
    {
        public string ObjectKey { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }

    public class ApproveUsageInfoResultDto
    {
        public int? TemplateId { get; set; }
    }

    public class ApproveUsageInfoResultResultDto
    {
        public int Status { get; set; }
        public int? SigningBatchId { get; set; }
    }

    public class ReturnUsageInfoResultDto
    {
        public string? Reason { get; set; }
    }

    public class CreateUsageInfoSigningBatchDto
    {
        public int TemplateId { get; set; }
    }

    public class UsageInfoSigningBatchResultDto
    {
        public int SigningBatchId { get; set; }
    }

    public class UsageInfoCatalogFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
    }

    public class UsageInfoCatalogOptionsDto
    {
        public int MaxFields { get; set; }
        public List<UsageInfoCatalogFieldDto> Fields { get; set; } = [];
    }
}
