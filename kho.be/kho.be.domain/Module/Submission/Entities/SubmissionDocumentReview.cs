using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Submission.Entities
{
    // Kết quả xử lý nghiệp vụ (TT05 Đ24.2–24.3) của hồ sơ thu nộp Chờ duyệt: một dòng mỗi văn bản, DocumentId null là đánh giá cả hồ sơ;
    // sửa ghi đè tới khi trình
    [Table(nameof(SubmissionDocumentReview), Schema = DbSchemas.ThuNop)]
    [Index(nameof(DossierId), nameof(DocumentId), Name = $"IX_{nameof(SubmissionDocumentReview)}_{nameof(DossierId)}_{nameof(DocumentId)}")]
    public class SubmissionDocumentReview : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int DossierId { get; set; }
        public int? DocumentId { get; set; }
        // REVIEW_RESULT_PASSED / REVIEW_RESULT_FAILED
        public int Result { get; set; }
        [MaxLength(SubmissionConst.REVIEW_REASON_MAX_LENGTH)]
        public string? Reason { get; set; }
        [MaxLength(450)]
        public string? ReviewedBy { get; set; }
        public DateTime? ReviewedDate { get; set; }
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
