using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Kết quả kiểm chữ ký số định kỳ (NĐ 113 Đ16.6): mỗi chữ ký một dòng, văn bản chưa ký / đọc lỗi một dòng; một lượt = một tác vụ nền.
    // Không xoá mềm, giữ mọi lượt làm vết kiểm tra
    [Table(nameof(SignatureCheckItem), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(BackgroundTaskId), nameof(Status), IsUnique = false, Name = $"IX_{nameof(SignatureCheckItem)}_{nameof(BackgroundTaskId)}_{nameof(Status)}")]
    public class SignatureCheckItem
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        public int BackgroundTaskId { get; set; }
        public int DossierId { get; set; }
        public int DocumentId { get; set; }
        // Thứ tự chữ ký trong PDF; null ở dòng Không có chữ ký / Lỗi đọc tệp
        public int? SignatureIndex { get; set; }
        [MaxLength(SignatureCheckConst.SIGNER_MAX_LENGTH)]
        public string? SignerName { get; set; }
        [MaxLength(SignatureCheckConst.SERIAL_MAX_LENGTH)]
        public string? SerialNumber { get; set; }
        [MaxLength(SignatureCheckConst.ISSUER_MAX_LENGTH)]
        public string? Issuer { get; set; }
        public DateTime? CertificateNotAfterUtc { get; set; }
        // SignatureCheckConst.STATUS_*
        public int Status { get; set; }
        [MaxLength(SignatureCheckConst.MESSAGE_MAX_LENGTH)]
        public string? Message { get; set; }
        public DateTime CheckedDate { get; set; }
    }
}
