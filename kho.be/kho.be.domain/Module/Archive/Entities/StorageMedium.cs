using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(StorageMedium), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(StorageMedium)}")]
    [Index(nameof(Code), IsUnique = true, Name = UniqueCodeIndexName)]
    public class StorageMedium : ISoftDelted
    {
        public const string UniqueCodeIndexName = $"IX_{nameof(StorageMedium)}_{nameof(Code)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(StorageMediumConst.CODE_MAX_LENGTH)]
        public string Code { get; set; } = String.Empty;
        [MaxLength(StorageMediumConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        public int Type { get; set; }
        [MaxLength(StorageMediumConst.SERIAL_NUMBER_MAX_LENGTH)]
        public string? SerialNumber { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? CapacityGb { get; set; }
        public int Purpose { get; set; }
        [MaxLength(StorageMediumConst.LOCATION_MAX_LENGTH)]
        public string? Location { get; set; }
        public DateTime InUseDate { get; set; }
        // Độ bền theo năm hoặc ngày hết độ bền theo nhà sản xuất; có ngày thì ngày thắng
        public int? DurabilityYears { get; set; }
        public DateTime? DurabilityEndDate { get; set; }
        public int Status { get; set; } = StorageMediumConst.STATUS_IN_USE;
        public int? ReplacedById { get; set; }
        public DateTime? ConvertedDate { get; set; }
        [MaxLength(StorageMediumConst.NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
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
