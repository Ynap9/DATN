namespace sh.be.applications.Module.Construction.Dtos.Submission
{
    public class ViewSubmissionDetailDto
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public int DocumentTypeId { get; set; }
        public string Name { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
        public string FileUrlS3Object { get; set; } = String.Empty;
        // Khác null khi file gốc đã giải phóng kho: proxy-file trả bản ký
        public DateTime? SourceReleasedDate { get; set; }
        public string ProfileRange { get; set; } = String.Empty;
        public string Box { get; set; } = String.Empty;
        public int StatusCheck { get; set; }
        public int StatusQa { get; set; }
        public string? QaReason { get; set; }
        public List<int> QaWrongDocumentFieldIds { get; set; } = new();
        public DateTime? CreatedDate { get; set; }
        public DateTime? ModifiedDate { get; set; }
        // Mốc phiên bản gộp ngày sửa văn bản và các ô; gửi lại khi lưu Check / QA để server phát hiện người khác vừa sửa
        public DateTime? VersionDate { get; set; }
        public string? ModifiedBy { get; set; }
        // Tên đăng nhập của ModifiedBy; null khi không tra được người dùng
        public string? ModifiedUserName { get; set; }
        // Số lần bị trả với người nhập đang giữ; null khi không ai giữ
        public int? ReturnCount { get; set; }
        public int? Position { get; set; }
        public int? TotalItems { get; set; }
        public List<SubmissionFieldDto> Fields { get; set; } = new();
    }
}
