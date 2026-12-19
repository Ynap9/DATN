using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Submission.Entities
{
    // Một dòng mục lục của đăng ký nộp (TT05 Đ20.3k): mục lục hồ sơ dùng ngày / số trang / mức độ tiếp cận,
    // mục lục tài liệu dùng nguồn gốc / số tài liệu; ReviewComment là ý kiến của kho trên dòng (Đ21.1b)
    [Table(nameof(SubmissionCatalogItem), Schema = DbSchemas.ThuNop)]
    [Index(nameof(RegistrationId), nameof(OrderNo), Name = $"IX_{nameof(SubmissionCatalogItem)}_{nameof(RegistrationId)}_{nameof(OrderNo)}")]
    public class SubmissionCatalogItem : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int RegistrationId { get; set; }
        public int OrderNo { get; set; }
        [MaxLength(SubmissionConst.CATALOG_CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(SubmissionConst.CATALOG_TITLE_MAX_LENGTH)]
        public string Title { get; set; } = String.Empty;
        [Column(TypeName = "date")]
        public DateTime? StartDate { get; set; }
        [Column(TypeName = "date")]
        public DateTime? EndDate { get; set; }
        public int? PageCount { get; set; }
        [MaxLength(SubmissionConst.CATALOG_ACCESS_MODE_MAX_LENGTH)]
        public string? AccessMode { get; set; }
        [MaxLength(SubmissionConst.CATALOG_SOURCE_MAX_LENGTH)]
        public string? Source { get; set; }
        public int? DocumentCount { get; set; }
        [MaxLength(SubmissionConst.CATALOG_NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
        [MaxLength(SubmissionConst.REVIEW_COMMENT_MAX_LENGTH)]
        public string? ReviewComment { get; set; }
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
