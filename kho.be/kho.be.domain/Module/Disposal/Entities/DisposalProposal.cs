using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Disposal.Entities
{
    // Đề nghị huỷ các dòng Xem xét hủy của một năm danh mục: ý kiến thẩm định, căn cứ quyết định và kết quả thực hiện giữ vĩnh viễn (TT05 Đ50)
    [Table(nameof(DisposalProposal), Schema = DbSchemas.Huy)]
    [Index(nameof(Code), IsUnique = true, Name = $"IX_{nameof(DisposalProposal)}_{nameof(Code)}")]
    [Index(nameof(Status), Name = $"IX_{nameof(DisposalProposal)}_{nameof(Status)}")]
    public class DisposalProposal : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        // HUY-<năm>-<số>, số đánh lại từ 1 mỗi năm
        [MaxLength(DisposalProposalConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        public int ListYear { get; set; }
        // DisposalProposalConst.STATUS_*
        public int Status { get; set; } = DisposalProposalConst.STATUS_DRAFT;
        [MaxLength(DisposalProposalConst.TEXT_MAX_LENGTH)]
        public string? Note { get; set; }
        // Người và ngày gửi thẩm định; bản Nháp chưa gửi thì để trống
        [MaxLength(450)]
        public string? ProposedBy { get; set; }
        public DateTime? ProposedDate { get; set; }
        [MaxLength(450)]
        public string? AppraisedBy { get; set; }
        public DateTime? AppraisedDate { get; set; }
        [MaxLength(DisposalProposalConst.TEXT_MAX_LENGTH)]
        public string? AppraisalOpinion { get; set; }
        // Lý do lần trả lại gần nhất
        [MaxLength(DisposalProposalConst.TEXT_MAX_LENGTH)]
        public string? ReturnReason { get; set; }
        // Quyết định ban hành ngoài hệ thống, chỉ lưu căn cứ
        [MaxLength(DisposalProposalConst.DECISION_NO_MAX_LENGTH)]
        public string? DecisionNo { get; set; }
        [Column(TypeName = "date")]
        public DateTime? DecisionDate { get; set; }
        [MaxLength(DisposalProposalConst.DECISION_SIGNER_MAX_LENGTH)]
        public string? DecisionSigner { get; set; }
        [MaxLength(DisposalProposalConst.OBJECT_KEY_MAX_LENGTH)]
        public string? DecisionObjectKey { get; set; }
        [MaxLength(450)]
        public string? ExecutedBy { get; set; }
        public DateTime? ExecutedDate { get; set; }
        // Tác vụ nền của lần thực hiện huỷ gần nhất
        public int? BackgroundTaskId { get; set; }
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
