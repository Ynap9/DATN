using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Category.Entities
{
    [Table(nameof(BusinessRule), Schema = DbSchemas.DanhMuc)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(BusinessRule)}")]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    public class BusinessRule : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(BusinessRule)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(BusinessRuleConst.GROUP_MAX_LENGTH)]
        public string Group { get; set; } = String.Empty;
        [MaxLength(BusinessRuleConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(BusinessRuleConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        [Precision(BusinessRuleConst.VALUE_PRECISION, BusinessRuleConst.VALUE_SCALE)]
        public decimal? Value { get; set; }
        [MaxLength(BusinessRuleConst.TEXT_VALUE_MAX_LENGTH)]
        public string? TextValue { get; set; }
        [MaxLength(BusinessRuleConst.UNIT_MAX_LENGTH)]
        public string? Unit { get; set; }
        public int? DayType { get; set; }
        [MaxLength(BusinessRuleConst.BASIS_MAX_LENGTH)]
        public string? Basis { get; set; }
        public int SortOrder { get; set; }
        public bool IsSystemSetting { get; set; }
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
