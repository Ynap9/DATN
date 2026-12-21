using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.Reader
{
    // Thông tin độc giả khai (TT06 PL V); quốc tịch Việt Nam thì là độc giả trong nước
    public class SaveReaderInfoDto
    {
        public string? FullName { get; set; }
        public DateTime? BirthDate { get; set; }
        public bool IsVietnamese { get; set; }
        public string? NationalityName { get; set; }
        public string? IdentityNo { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? Organization { get; set; }
        public string? PriorityNote { get; set; }
        public string? ResearchTopic { get; set; }
        public string? Note { get; set; }
    }
}
