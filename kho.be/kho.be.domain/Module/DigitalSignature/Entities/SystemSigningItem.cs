using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.DigitalSignature;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.DigitalSignature.Entities
{
    // Nối file của lô ký với đối tượng nghiệp vụ nhận bản đã ký: một đối tượng ký được nhiều lần (ký lại), một lô ký nhiều đối tượng
    [Table(nameof(SystemSigningItem), Schema = DbSchemas.KySo)]
    [Index(nameof(SigningBatchFileId), IsUnique = true, Name = $"IX_{nameof(SystemSigningItem)}_{nameof(SigningBatchFileId)}")]
    [Index(nameof(RefType), nameof(RefId), Name = $"IX_{nameof(SystemSigningItem)}_{nameof(RefType)}_{nameof(RefId)}")]
    public class SystemSigningItem
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int SigningBatchId { get; set; }
        public int SigningBatchFileId { get; set; }
        [MaxLength(SystemSigningConst.REF_TYPE_MAX_LENGTH)]
        public string RefType { get; set; } = String.Empty;
        public int RefId { get; set; }
        // Ngày đối tượng đã nhận bản đã ký; null là chưa ký xong hoặc áp lỗi
        public DateTime? AppliedDate { get; set; }
        [MaxLength(SystemSigningConst.APPLY_ERROR_MAX_LENGTH)]
        public string? ApplyError { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
