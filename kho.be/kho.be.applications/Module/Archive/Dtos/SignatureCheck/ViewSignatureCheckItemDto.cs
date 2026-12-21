using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.AspNetCore.Mvc;

namespace kho.be.applications.Module.Archive.Dtos.SignatureCheck
{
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

}
