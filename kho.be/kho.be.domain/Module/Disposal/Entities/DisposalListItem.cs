using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Disposal.Entities
{
    // Một dòng danh mục tài liệu hết giá trị (TT05 Đ48): DocumentId null là cả hồ sơ; một hồ sơ / tài liệu chỉ một dòng Xem xét hủy đang mở
    [Table(nameof(DisposalListItem), Schema = DbSchemas.Huy)]
    [Index(nameof(ListYear), nameof(Status), Name = $"IX_{nameof(DisposalListItem)}_{nameof(ListYear)}_{nameof(Status)}")]
    public class DisposalListItem : ISoftDelted
    {
        public const string UniqueOpenIndexName = $"IX_{nameof(DisposalListItem)}_Open";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        // Năm danh mục = năm đưa vào
        public int ListYear { get; set; }
        public int DossierId { get; set; }
        public int? DocumentId { get; set; }
        // DisposalConst.REASON_*
        public int Reason { get; set; }
        // Câu lý do huỷ in ra danh mục
        [MaxLength(DisposalConst.REASON_TEXT_MAX_LENGTH)]
        public string ReasonText { get; set; } = String.Empty;
        [MaxLength(DisposalConst.NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
        // DisposalConst.STATUS_*
        public int Status { get; set; } = DisposalConst.STATUS_REVIEW;
        [MaxLength(450)]
        public string? HandledBy { get; set; }
        public DateTime? HandledDate { get; set; }
        [MaxLength(DisposalConst.HANDLE_NOTE_MAX_LENGTH)]
        public string? HandleNote { get; set; }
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
