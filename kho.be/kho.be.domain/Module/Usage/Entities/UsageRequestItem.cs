using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Một hồ sơ (phiếu đọc) hoặc một văn bản (phiếu sao) trong phiếu yêu cầu; lưu trữ cho ý kiến và trả kết quả từng dòng (TT05 Đ36.1)
    [Table(nameof(UsageRequestItem), Schema = DbSchemas.SuDung)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(UsageRequestItem)}")]
    [Index(nameof(RequestId), IsUnique = false, Name = $"IX_{nameof(UsageRequestItem)}_{nameof(RequestId)}")]
    [Index(nameof(DossierId), IsUnique = false, Name = $"IX_{nameof(UsageRequestItem)}_{nameof(DossierId)}")]
    public class UsageRequestItem : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int RequestId { get; set; }
        public int DossierId { get; set; }
        public int? DocumentId { get; set; }
        public int? FromPage { get; set; }
        public int? ToPage { get; set; }
        public int? CopyFormat { get; set; }
        public int? AuthType { get; set; }
        // Chế độ sử dụng của hồ sơ lúc lập phiếu, quyết định dòng có phải trình QLNN không
        [MaxLength(UsageRequestConst.MODE_MAX_LENGTH)]
        public string ModeSnapshot { get; set; } = String.Empty;
        public int Status { get; set; }
        [MaxLength(UsageRequestConst.OPINION_MAX_LENGTH)]
        public string? ReviewOpinion { get; set; }
        [MaxLength(UsageRequestConst.OPINION_MAX_LENGTH)]
        public string? RejectReason { get; set; }
        [MaxLength(450)]
        public string? ReviewedBy { get; set; }
        public DateTime? ReviewedDate { get; set; }
        public DateTime? StateSubmittedDate { get; set; }
        [MaxLength(UsageRequestConst.OPINION_MAX_LENGTH)]
        public string? StateOpinion { get; set; }
        [MaxLength(450)]
        public string? StateBy { get; set; }
        public DateTime? StateDate { get; set; }
        public int? BatchNo { get; set; }
        [MaxLength(450)]
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovedDate { get; set; }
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
