using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.Reader
{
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
