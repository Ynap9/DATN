using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
    public class StartSignatureCheckDto
    {
        // Bấm lại cùng RequestId (lỗi mạng) trả lại lượt cũ
        public Guid RequestId { get; set; }
    }

    public class SignatureCheckTaskParametersDto
    {
    }

    public class SignatureCheckCountDto
    {
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public int Count { get; set; }
    }

    public class SignatureCheckResultDto
    {
        public int DocumentCount { get; set; }
        public List<SignatureCheckCountDto> Counts { get; set; } = [];
    }

    public class ViewSignatureCheckRunDto
    {
        public int BackgroundTaskId { get; set; }
        public int Status { get; set; }
        public int Progress { get; set; }
        public string? ProgressText { get; set; }
        public string? ErrorMessage { get; set; }
        // Job tháng tạo (người tạo "system") hay bấm "Kiểm ngay"
        public bool IsScheduled { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        // Số văn bản đã kiểm và số dòng theo từng trạng thái (đủ mọi trạng thái, 0 vẫn trả)
        public int DocumentCount { get; set; }
        public List<SignatureCheckCountDto> Counts { get; set; } = [];
    }

    public class FindPagingSignatureCheckRunDto : BaseRequestPagingDto
    {
    }

    public class FindPagingSignatureCheckItemDto : BaseRequestPagingDto
    {
        // Lặp lại tham số để lọc nhiều trạng thái: ?status=3&status=4
        [FromQuery(Name = "status")]
        public List<int>? Statuses { get; set; }
        [FromQuery(Name = "fondsId")]
        public int? FondsId { get; set; }
    }

    public class SignatureCheckOpenBatchDto
    {
        public int SigningBatchId { get; set; }
        public string? CreatedByName { get; set; }
        // Chỉ chủ lô mở lô ra ký / hủy được
        public bool IsOwner { get; set; }
    }

    public class ViewSignatureCheckItemDto
    {
        public long Id { get; set; }
        public int DossierId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public int FondsId { get; set; }
        public string? FondsCode { get; set; }
        public int DocumentId { get; set; }
        public string DocId { get; set; } = String.Empty;
        public string? Subject { get; set; }
        public string FileName { get; set; } = String.Empty;
        // Văn bản còn ở hồ sơ Đang lưu
        public bool IsArchived { get; set; }
        // Lô ký chưa xong đang giữ văn bản; null là không có
        public SignatureCheckOpenBatchDto? OpenBatch { get; set; }
        // Lần ký gần nhất nếu ký sau lượt kiểm này
        public DateTime? SignedDate { get; set; }
        public int? SignatureIndex { get; set; }
        public string? SignerName { get; set; }
        public string? SerialNumber { get; set; }
        public string? Issuer { get; set; }
        public DateTime? CertificateNotAfterUtc { get; set; }
        public int Status { get; set; }
        public string StatusName { get; set; } = String.Empty;
        public string? Message { get; set; }
        public DateTime CheckedDate { get; set; }
    }

    public class CreateResignBatchDto
    {
        public List<int> DocumentIds { get; set; } = [];
        public int TemplateId { get; set; }
    }

    public class CreateResignBatchResultDto
    {
        // Mở màn Ký số ?batchId= để ký
        public int SigningBatchId { get; set; }
    }

    public class ViewDocumentVersionDto
    {
        // null ở dòng hiện hành (xem bằng API mở văn bản)
        public int? VersionId { get; set; }
        public int VersionNo { get; set; }
        public bool IsCurrent { get; set; }
        public int? Reason { get; set; }
        public string? ReasonName { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedByName { get; set; }
        public long FileSize { get; set; }
        public string Sha256 { get; set; } = String.Empty;
    }

    public class ViewDocumentVersionFileUrlDto
    {
        public string Url { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
