using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Category.Entities
{
    [Table(nameof(HolidayYear), Schema = DbSchemas.DanhMuc)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(HolidayYear)}")]
    [Index(nameof(Year), IsUnique = true, Name = UniqueYearIndexName)]
    public class HolidayYear : ISoftDelted
    {
        public const string UniqueYearIndexName = $"IX_{nameof(HolidayYear)}_{nameof(Year)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int Year { get; set; }
        public int Status { get; set; }
        public DateTime? GeneratedDate { get; set; }
        [MaxLength(450)]
        public string? ConfirmedBy { get; set; }
        public DateTime? ConfirmedDate { get; set; }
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
