using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Nội dung thống nhất khi Đồng ý (TT05 Đ21.2) + phông gắn cho đăng ký
    public class AgreeRegistrationDto
    {
        public int? FondsId { get; set; }
        public string? AgreedRequirement { get; set; }
        public string? AgreedMethod { get; set; }
        public DateTime? AgreedFromDate { get; set; }
        public DateTime? AgreedToDate { get; set; }
    }
}
