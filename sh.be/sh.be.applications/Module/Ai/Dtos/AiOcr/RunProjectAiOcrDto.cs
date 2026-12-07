namespace sh.be.applications.Module.Ai.Dtos.AiOcr
{
    public class RunProjectAiOcrDto
    {
        public Guid RequestId { get; set; }
        // null = chưa chọn; OVERWRITE = ghi đè cả văn bản đã sửa; SKIP = bỏ qua văn bản đã sửa
        public string? EditedMode { get; set; }
    }

    public class ViewRunProjectAiOcrDto
    {
        // null khi cần người bấm chọn cách xử lý văn bản đã sửa
        public int? BackgroundTaskId { get; set; }
        public bool NeedsConfirmation { get; set; }
        public string? EditedMode { get; set; }
        // Văn bản sẽ đọc: chưa ký số, thuộc loại tài liệu đọc được
        public int SubmissionCount { get; set; }
        public int EditedCount { get; set; }
        public int SignedCount { get; set; }
        public List<ViewAiOcrDocumentTypeDto> DocumentTypes { get; set; } = [];
    }

    public class ViewAiOcrDocumentTypeDto
    {
        public int DocumentTypeId { get; set; }
        public string DocumentTypeName { get; set; } = String.Empty;
        public int SubmissionCount { get; set; }
        public int EditedCount { get; set; }
        // null = đọc được; có chữ = bỏ qua cả loại và lý do
        public string? SkipReason { get; set; }
    }

    public class AiOcrProjectParametersDto
    {
        public string EditedMode { get; set; } = String.Empty;
    }

    public class AiOcrProjectResultDto
    {
        public int Total { get; set; }
        public int AlreadyHandled { get; set; }
        public int Written { get; set; }
        public int Unchanged { get; set; }
        public int SkippedEdited { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
        public long Tokens { get; set; }
        public int ChangedFieldCount { get; set; }
        public List<string> SkippedDocumentTypes { get; set; } = [];
    }

    public class AiOcrCandidateDto
    {
        public int SubmissionId { get; set; }
        public int DocumentTypeId { get; set; }
        public bool IsEdited { get; set; }
        public bool IsSigned { get; set; }
    }

    public class AiOcrSubmissionDto : AiOcrCandidateDto
    {
        public string FileName { get; set; } = String.Empty;
        public string FileUrlS3Object { get; set; } = String.Empty;
    }

    public class AiOcrDocumentTypeNameDto
    {
        public int DocumentTypeId { get; set; }
        public string Name { get; set; } = String.Empty;
    }
}
