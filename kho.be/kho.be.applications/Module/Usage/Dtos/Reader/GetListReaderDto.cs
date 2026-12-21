using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.Reader
{
    public class GetListReaderDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = String.Empty;
        public string IdentityNo { get; set; } = String.Empty;
        public string Email { get; set; } = String.Empty;
        public string NationalityName { get; set; } = String.Empty;
        public int Nationality { get; set; }
        public string NationalityScopeName { get; set; } = String.Empty;
        public int OrganizationScope { get; set; }
        public string OrganizationScopeName { get; set; } = String.Empty;
        public string? Organization { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public DateTime? CreatedDate { get; set; }
        public DateTime Deadline { get; set; }
        public bool IsOverdue { get; set; }
    }
}
