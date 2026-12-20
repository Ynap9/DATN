using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Category.Entities
{
    [Table(nameof(Agency), Schema = DbSchemas.DanhMuc)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(Agency)}")]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    public class Agency : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(Agency)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(AgencyConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(AgencyConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        [MaxLength(AgencyConst.SHORT_NAME_MAX_LENGTH)]
        public string ShortName { get; set; } = String.Empty;
        [MaxLength(AgencyConst.PARENT_NAME_MAX_LENGTH)]
        public string? ParentName { get; set; }
        [MaxLength(AgencyConst.ADDRESS_MAX_LENGTH)]
        public string? Address { get; set; }
        [MaxLength(AgencyConst.CONTACT_NAME_MAX_LENGTH)]
        public string? ContactName { get; set; }
        [MaxLength(AgencyConst.PHONE_MAX_LENGTH)]
        public string? Phone { get; set; }
        [MaxLength(AgencyConst.EMAIL_MAX_LENGTH)]
        public string? Email { get; set; }
        [MaxLength(AgencyConst.NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
        public int Status { get; set; }
        // Lần cuối job tháng nhắc cơ quan sắp / quá hạn nộp vào lưu trữ lịch sử; mỗi kỳ hạn nhắc một lần
        public DateTime? LastDueRemindedDate { get; set; }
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
