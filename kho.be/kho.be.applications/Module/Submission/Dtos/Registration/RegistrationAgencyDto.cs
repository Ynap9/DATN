using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Cơ quan của tài khoản đang đăng nhập, để màn lập đăng ký hiện b, c
    public class RegistrationAgencyDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
        public string ShortName { get; set; } = String.Empty;
    }
}
