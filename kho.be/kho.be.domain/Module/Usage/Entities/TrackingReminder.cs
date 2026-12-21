using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Mốc đã nhắc của một việc đang chờ: mỗi việc mỗi mốc (Đến hạn / Quá hạn) chỉ nhắc một lần. RefType là loại việc của TrackingConst
    [Table(nameof(TrackingReminder), Schema = DbSchemas.SuDung)]
    [Index(nameof(RefType), nameof(RefId), nameof(Milestone), IsUnique = true, Name = $"IX_{nameof(TrackingReminder)}_{nameof(RefType)}_{nameof(RefId)}_{nameof(Milestone)}")]
    public class TrackingReminder
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int RefType { get; set; }
        public int RefId { get; set; }
        public int Milestone { get; set; }
        public DateTime SentDate { get; set; }
    }
}
