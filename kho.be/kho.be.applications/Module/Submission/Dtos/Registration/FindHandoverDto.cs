namespace kho.be.applications.Module.Submission.Dtos.Registration
{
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
        // Có ít nhất một gói Hợp lệ thì lưu / tải được
        public bool HasPassedPackage { get; set; }
        public SaveHandoverDto? Saved { get; set; }
    }
}
