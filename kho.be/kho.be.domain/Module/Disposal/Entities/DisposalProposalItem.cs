using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Disposal;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Disposal.Entities
{
    // Một dòng danh mục trong đề nghị huỷ: ý kiến thẩm định và kết quả huỷ của riêng dòng; một dòng danh mục chỉ ở một đề nghị chưa xong
    [Table(nameof(DisposalProposalItem), Schema = DbSchemas.Huy)]
    [Index(nameof(ProposalId), nameof(ListItemId), IsUnique = true, Name = $"IX_{nameof(DisposalProposalItem)}_{nameof(ProposalId)}_{nameof(ListItemId)}")]
    [Index(nameof(ListItemId), Name = $"IX_{nameof(DisposalProposalItem)}_{nameof(ListItemId)}")]
    public class DisposalProposalItem
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int ProposalId { get; set; }
        public int ListItemId { get; set; }
        public int DossierId { get; set; }
        // null là cả hồ sơ
        public int? DocumentId { get; set; }
        // Viên chức đã tích "Đã xem cảnh báo" (NĐ 113 Đ20.3)
        public bool WarningAcknowledged { get; set; }
        // DisposalProposalConst.APPRAISAL_*
        public int? AppraisalResult { get; set; }
        // Ý kiến Không đồng ý thành lý do Giữ lại của dòng danh mục nên cùng độ dài
        [MaxLength(DisposalConst.HANDLE_NOTE_MAX_LENGTH)]
        public string? AppraisalNote { get; set; }
        // DisposalProposalConst.EXECUTE_*
        public int? ExecuteStatus { get; set; }
        [MaxLength(DisposalProposalConst.TEXT_MAX_LENGTH)]
        public string? ExecuteError { get; set; }
        public DateTime? ExecutedDate { get; set; }
    }
}
