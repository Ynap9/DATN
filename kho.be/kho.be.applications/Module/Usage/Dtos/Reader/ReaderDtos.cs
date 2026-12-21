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

    public class RegisterReaderDto : SaveReaderInfoDto
    {
        public IFormFile? Attachment { get; set; }
    }

    public class UpdateReaderDto : SaveReaderInfoDto
    {
        public int OrganizationScope { get; set; }
    }

    public class ApproveReaderDto
    {
        public int OrganizationScope { get; set; }
    }

    public class RejectReaderDto
    {
        public string? Reason { get; set; }
    }

    public class FindPagingReaderDto : BaseRequestPagingDto
    {
        public int? Status { get; set; }
    }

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

    public class FindReaderByIdDto : GetListReaderDto
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime? BirthDate { get; set; }
        public bool IsVietnamese { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? PriorityNote { get; set; }
        public string? ResearchTopic { get; set; }
        public string? Note { get; set; }
        public string? AttachmentFileName { get; set; }
        public string? ReviewedByName { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public string? RejectReason { get; set; }
        public List<ReaderHistoryDto> Histories { get; set; } = [];
    }

    public class ReaderHistoryDto
    {
        public int? FromStatus { get; set; }
        public string? FromStatusName { get; set; }
        public int ToStatus { get; set; }
        public string ToStatusName { get; set; } = String.Empty;
        public string? Note { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
