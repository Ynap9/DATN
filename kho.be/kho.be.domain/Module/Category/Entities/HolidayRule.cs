using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Category.Entities
{
    [Table(nameof(HolidayRule), Schema = DbSchemas.DanhMuc)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(HolidayRule)}")]
    public class HolidayRule : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(HolidayConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        public int CalendarType { get; set; }
        // Ngày / tháng bắt đầu theo lịch CalendarType
        public int Day { get; set; }
        public int Month { get; set; }
        public int DayCount { get; set; }
        public int FromYear { get; set; }
        [MaxLength(HolidayConst.NOTE_MAX_LENGTH)]
        public string? Note { get; set; }
        public bool IsActive { get; set; }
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
