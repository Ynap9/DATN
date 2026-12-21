using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Bản cấp cho một dòng phiếu đã duyệt: bản đọc (chỉ ghi mốc, không có tệp), bản sao, bản sao có xác thực, gói DIP, bản giấy (TT05 Đ37, 40–43);
    // kết quả cung cấp thông tin của cả phiếu (Đ47.4)
    [Table(nameof(UsageCopy), Schema = DbSchemas.SuDung)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(UsageCopy)}")]
    [Index(nameof(RequestId), IsUnique = false, Name = $"IX_{nameof(UsageCopy)}_{nameof(RequestId)}")]
    [Index(nameof(RequestItemId), IsUnique = false, Name = $"IX_{nameof(UsageCopy)}_{nameof(RequestItemId)}")]
    [Index(nameof(Status), IsUnique = false, Name = $"IX_{nameof(UsageCopy)}_{nameof(Status)}")]
    public class UsageCopy : ISoftDelted
    {
        public const string UniqueAuthNoIndexName = $"IX_{nameof(UsageCopy)}_{nameof(AuthNo)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int RequestId { get; set; }
        // Kết quả cung cấp thông tin là của cả phiếu nên không có dòng / hồ sơ
        public int? RequestItemId { get; set; }
        public int Kind { get; set; }
        public int? DocumentId { get; set; }
        public int? DossierId { get; set; }
        // Bản sao: PDF đã đóng chữ; bản xác thực: PDF chờ ký; DIP: tệp văn bản xác thực chờ ký
        [MaxLength(UsageCopyConst.OBJECT_KEY_MAX_LENGTH)]
        public string? ObjectKey { get; set; }
        [MaxLength(UsageCopyConst.OBJECT_KEY_MAX_LENGTH)]
        public string? SignedObjectKey { get; set; }
        // Gói DIP đã đóng ZIP
        [MaxLength(UsageCopyConst.OBJECT_KEY_MAX_LENGTH)]
        public string? PackageObjectKey { get; set; }
        [MaxLength(UsageCopyConst.AUTH_NO_MAX_LENGTH)]
        public string? AuthNo { get; set; }
        public int? SigningBatchId { get; set; }
        [MaxLength(450)]
        public string? SignedBy { get; set; }
        public DateTime? SignedDate { get; set; }
        [MaxLength(450)]
        public string IssuedBy { get; set; } = String.Empty;
        public DateTime IssuedDate { get; set; }
        public DateTime? DownloadUntil { get; set; }
        public DateTime? PurgeDate { get; set; }
        public DateTime? PurgedDate { get; set; }
        public int DownloadCount { get; set; }
        public int Status { get; set; }
        [MaxLength(UsageCopyConst.ERROR_TEXT_MAX_LENGTH)]
        public string? ErrorText { get; set; }
        // Ghi chú lúc cấp bản giấy
        [MaxLength(UsageCopyConst.NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        [MaxLength(450)]
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
