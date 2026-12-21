namespace kho.be.applications.Module.Usage.Dtos.UsageCopy
{
    public class IssueUsageCopyDto
    {
        public int RequestId { get; set; }
        public List<int> ItemIds { get; set; } = [];
    }

    public class MarkPaperIssuedDto : IssueUsageCopyDto
    {
        public string? Note { get; set; }
    }

    public class CreateUsageCopySigningBatchDto
    {
        public List<int> CopyIds { get; set; } = [];
        public int TemplateId { get; set; }
    }

    public class PackageUsageDipDto
    {
        public List<int> CopyIds { get; set; } = [];
    }

    public class UsageCopyTaskResultDto
    {
        public int BackgroundTaskId { get; set; }
    }

    public class UsageCopySigningBatchResultDto
    {
        public int SigningBatchId { get; set; }
    }

    // Tham số tác vụ nền cấp bản / dựng DIP: các bản cấp của một phiếu
    public class UsageCopyTaskParametersDto
    {
        public int RequestId { get; set; }
        public List<int> CopyIds { get; set; } = [];
    }

    public class GetListUsageCopyDto
    {
        public int Id { get; set; }
        public int? RequestItemId { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = String.Empty;
        public int? DossierId { get; set; }
        public string? FileCode { get; set; }
        public int? DocumentId { get; set; }
        public string? DocId { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? AuthNo { get; set; }
        public int? SigningBatchId { get; set; }
        public string? SignedByName { get; set; }
        public DateTime? SignedDate { get; set; }
        public string? IssuedByName { get; set; }
        public DateTime IssuedDate { get; set; }
        public DateTime? DownloadUntil { get; set; }
        public DateTime? PurgeDate { get; set; }
        public DateTime? PurgedDate { get; set; }
        public int DownloadCount { get; set; }
        public string? ErrorText { get; set; }
        public string? Note { get; set; }
        // Độc giả bấm Đọc (bản đọc) / Tải (bản sao, bản xác thực, DIP) được lúc này
        public bool CanOpen { get; set; }
        // Bản đọc: các văn bản của hồ sơ để mở
        public List<UsageCopyDocumentDto> Documents { get; set; } = [];
    }

    public class UsageCopyDocumentDto
    {
        public int Id { get; set; }
        public string DocId { get; set; } = String.Empty;
        public int OrderNo { get; set; }
        public string? Subject { get; set; }
    }

    public class UsageCopyFileDto
    {
        public byte[] Content { get; set; } = [];
        public string FileName { get; set; } = String.Empty;
        public string ContentType { get; set; } = String.Empty;
    }
}
