using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.applications.Module.Construction.Dtos.QaAssignment
{
    public class FindPagingQaTicketDto : BaseRequestPagingDto
    {
        public int? ProjectId { get; set; }
        public int? DocumentTypeId { get; set; }
        public string? QaUserId { get; set; }
        public string? Mode { get; set; }
        public string? Status { get; set; }
        // Lọc nhiều trạng thái cùng lúc (cộng với Status nếu có)
        public List<string>? Statuses { get; set; }
        public int? DataTicketId { get; set; }
    }
}
