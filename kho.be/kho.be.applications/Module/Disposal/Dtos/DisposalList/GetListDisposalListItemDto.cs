using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalList
{
    // Một dòng bảng: cấp hồ sơ hoặc tài liệu (Level), mã và tiêu đề theo cấp
    public class GetListDisposalListItemDto
    {
        public int Id { get; set; }
        public int ListYear { get; set; }
        public string Level { get; set; } = String.Empty;
        public int DossierId { get; set; }
        public int? DocumentId { get; set; }
        public string Code { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string? Maintenance { get; set; }
        public string? MaintenanceName { get; set; }
        public int? DocumentCount { get; set; }
        public int? NumberOfPage { get; set; }
        public int Reason { get; set; }
        public string ReasonName { get; set; } = String.Empty;
        public string ReasonText { get; set; } = String.Empty;
        public string? Note { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? HandleNote { get; set; }
        public DateTime? HandledDate { get; set; }
        // Chỉ dòng Xem xét hủy; có cảnh báo thì phải tích "Đã xem cảnh báo" khi đưa vào đề nghị huỷ
        public List<DisposalWarningDto> Warnings { get; set; } = [];
        // Đề nghị huỷ chưa xong đang giữ dòng Xem xét hủy: không chọn, gia hạn, giữ lại riêng được
        public int? ProposalId { get; set; }
        public string? ProposalCode { get; set; }
    }

    // Type theo DisposalConst.WARNING_*
    public class DisposalWarningDto
    {
        public int Type { get; set; }
        public string Text { get; set; } = String.Empty;
    }
}
