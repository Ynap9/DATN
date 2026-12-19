using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Submission;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Submission.Entities
{
    // Lịch sử đổi trạng thái dùng chung cho các đối tượng thu nộp (RefType: đăng ký, gói nộp ở task sau); chỉ thêm, không xoá
    [Table(nameof(SubmissionStatusHistory), Schema = DbSchemas.ThuNop)]
    [Index(nameof(RefType), nameof(RefId), Name = $"IX_{nameof(SubmissionStatusHistory)}_{nameof(RefType)}_{nameof(RefId)}")]
    public class SubmissionStatusHistory
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        [MaxLength(SubmissionConst.HISTORY_REF_TYPE_MAX_LENGTH)]
        public string RefType { get; set; } = String.Empty;
        public int RefId { get; set; }
        public int? FromStatus { get; set; }
        public int ToStatus { get; set; }
        [MaxLength(SubmissionConst.HISTORY_NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
