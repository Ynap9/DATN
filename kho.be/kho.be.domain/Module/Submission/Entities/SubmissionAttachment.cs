using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Submission.Entities
{
    // Tài liệu kèm theo hồ sơ nộp (TT05 Đ22.1a): lịch sử đơn vị hình thành phông, lịch sử phông, phương án phân loại, hướng dẫn
    // xác định giá trị; tệp nằm trên kho tệp, không kiểm nội dung
    [Table(nameof(SubmissionAttachment), Schema = DbSchemas.ThuNop)]
    [Index(nameof(RegistrationId), Name = $"IX_{nameof(SubmissionAttachment)}_{nameof(RegistrationId)}")]
    public class SubmissionAttachment : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int RegistrationId { get; set; }
        public int Kind { get; set; }
        [MaxLength(SubmissionConst.FILE_NAME_MAX_LENGTH)]
        public string FileName { get; set; } = String.Empty;
        [MaxLength(SubmissionConst.OBJECT_KEY_MAX_LENGTH)]
        public string ObjectKey { get; set; } = String.Empty;
        public long Size { get; set; }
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
