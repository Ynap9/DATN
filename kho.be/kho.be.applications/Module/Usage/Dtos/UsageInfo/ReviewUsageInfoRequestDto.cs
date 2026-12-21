using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageInfo
{
    public class ReviewUsageInfoRequestDto
    {
        public bool Agree { get; set; }
        public string? Reason { get; set; }
    }
}
