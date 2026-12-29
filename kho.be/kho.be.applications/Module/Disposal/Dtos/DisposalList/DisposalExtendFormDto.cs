using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Disposal.Dtos.DisposalList
{
    // DataType theo PackageSchemaFieldConst.DATA_TYPE_*; Options có khi trường lấy giá trị từ bảng mã
    public class DisposalMissingFieldDto
    {
        public string Element { get; set; } = String.Empty;
        public string Label { get; set; } = String.Empty;
        public int DataType { get; set; }
        public List<DisposalCodeOptionDto> Options { get; set; } = [];
    }

    // Dữ liệu hộp gia hạn: thời hạn hiện tại, các thời hạn dài hơn để chọn, trường bắt buộc còn thiếu.
    // Dòng hồ sơ điền trường thiếu ngay trong hộp, dòng tài liệu phải sửa ở văn bản trước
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
}
