using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalList
{
    // Year null là năm hiện tại; Keyword tìm theo mã hồ sơ / mã tài liệu / tiêu đề
    public class FindPagingDisposalListDto : BaseRequestPagingDto
    {
        public int? Year { get; set; }
        public int? Reason { get; set; }
        public int? Status { get; set; }
    }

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

    public class RetainDisposalItemDto
    {
        public string? Reason { get; set; }
    }

    public class UpdateDisposalNoteDto
    {
        public string? Note { get; set; }
    }

    // Values: trường bắt buộc còn thiếu của hồ sơ (mã thẻ → giá trị), điền trong hộp gia hạn
    public class ExtendDisposalItemDto
    {
        public string? Maintenance { get; set; }
        public string? Reason { get; set; }
        public Dictionary<string, string?> Values { get; set; } = [];
    }

    public class DisposalCodeOptionDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
    }

    // DataType theo PackageSchemaFieldConst.DATA_TYPE_*; Options có khi trường lấy giá trị từ bảng mã
    public class DisposalMissingFieldDto
    {
        public string Element { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public List<DisposalCodeOptionDto> Options { get; set; } = [];
    }

    // Dữ liệu hộp gia hạn: thời hạn hiện tại, các thời hạn dài hơn để chọn, trường bắt buộc còn thiếu (chỉ dòng hồ sơ)
    public class DisposalExtendFormDto
    {
        public int Id { get; set; }
        public string Level { get; set; } = String.Empty;
        public string Code { get; set; } = String.Empty;
        public string Title { get; set; } = String.Empty;
        public string? Maintenance { get; set; }
        public string? MaintenanceName { get; set; }
        public int? ExpiryYear { get; set; }
        public List<DisposalCodeOptionDto> MaintenanceOptions { get; set; } = [];
        public List<DisposalMissingFieldDto> MissingFields { get; set; } = [];
    }

    // Số, ký hiệu và địa danh in ở đầu danh mục; ngày lập là ngày kết xuất
    public class ExportDisposalListDto
    {
        public int Year { get; set; }
        public string? SymbolNo { get; set; }
        public string? PlaceName { get; set; }
    }

    public class DisposalScanResultDto
    {
        public int ListYear { get; set; }
        public int ExpiredDossierCount { get; set; }
        public int ExpiredDocumentCount { get; set; }
        public int DuplicateDossierCount { get; set; }
    }
}
