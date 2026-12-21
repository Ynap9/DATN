using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalList
{
    // Values: trường bắt buộc còn thiếu của hồ sơ (mã thẻ → giá trị), điền trong hộp gia hạn
    public class ExtendDisposalItemDto
    {
        public string? Maintenance { get; set; }
        public string? Reason { get; set; }
        public Dictionary<string, string?> Values { get; set; } = [];
    }
}
