namespace kho.be.applications.Module.Submission.Dtos.Registration
{
    // Phần viên chức nhập của Biên bản thu nộp khi nộp trực tiếp (TT05 Đ22.2đ); lưu nguyên vào HandoverJson
    public class SaveHandoverDto
    {
        public string? SymbolNo { get; set; }
        public string? PlaceName { get; set; }
        public DateTime? HandoverTime { get; set; }
        public int? DeviceCount { get; set; }
        public string? DeviceDescription { get; set; }
        public string? DeliveredBy { get; set; }
        public string? ReceivedBy { get; set; }
        public string? Note { get; set; }
    }

    // Biên bản thu nộp: phần hệ thống tự điền (chỉ đọc) và phần đã lưu
    public class FindHandoverDto
    {
        public string? RegistrationCode { get; set; }
        public string AgencyCode { get; set; } = String.Empty;
        public string AgencyName { get; set; } = String.Empty;
        public int? SubmissionNo { get; set; }
        public int CatalogCount { get; set; }
        public int ReceivedCount { get; set; }
        public long TotalSize { get; set; }
        public string TotalSizeText { get; set; } = String.Empty;
        // Có ít nhất một gói Hợp lệ thì lưu / tải được (1102)
        public bool HasPassedPackage { get; set; }
        public SaveHandoverDto? Saved { get; set; }
    }
}
