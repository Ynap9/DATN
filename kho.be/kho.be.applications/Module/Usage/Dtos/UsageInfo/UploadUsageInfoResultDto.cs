using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageInfo
{
    // Lưu kết quả: thay tệp PDF, thêm / bỏ tệp kèm, ghi chỉ dẫn địa chỉ lưu trữ
    public class UploadUsageInfoResultDto
    {
        public IFormFile? File { get; set; }
        public List<IFormFile> Extras { get; set; } = [];
        public List<string> RemoveExtraObjectKeys { get; set; } = [];
        public string? Note { get; set; }
    }
}
