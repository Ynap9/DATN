using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Submission.Entities
{
    // Quyết định phê duyệt và biên bản của một đăng ký nộp (TT05 Đ25), ký số trên kho; biên bản giao nhận / trả lại còn giữ bản
    // cơ quan nộp ký lại. Phần nhập tay của văn bản giữ ở InputJson để sinh lại được
    [Table(nameof(SubmissionMinutes), Schema = DbSchemas.ThuNop)]
    [Index(nameof(RegistrationId), Name = $"IX_{nameof(SubmissionMinutes)}_{nameof(RegistrationId)}")]
    public class SubmissionMinutes : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int RegistrationId { get; set; }
        public int Kind { get; set; }
        [MaxLength(SubmissionConst.OBJECT_KEY_MAX_LENGTH)]
        public string? ObjectKey { get; set; }
        [MaxLength(SubmissionConst.OBJECT_KEY_MAX_LENGTH)]
        public string? SignedObjectKey { get; set; }
        [MaxLength(SubmissionConst.OBJECT_KEY_MAX_LENGTH)]
        public string? SignedByAgencyObjectKey { get; set; }
        public int? SigningBatchId { get; set; }
        public int Status { get; set; }
        public string? InputJson { get; set; }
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
