using kho.be.shared.HttpRequest.BaseRequest;
using kho.be.applications.Module.Usage.Dtos.UsageInfo;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageRequest
{
    // QLNN cho ý kiến từng dòng, hoặc ý kiến chung áp mọi dòng đang trình (TT05 Đ36.2b)
    public class StateReviewUsageRequestDto
    {
        public List<StateReviewUsageRequestItemDto> Items { get; set; } = [];
        public bool? GeneralAgree { get; set; }
        public string? GeneralOpinion { get; set; }
    }

    public class StateReviewUsageRequestItemDto
    {
        public int ItemId { get; set; }
        public bool Agree { get; set; }
        public string? Opinion { get; set; }
    }
}
