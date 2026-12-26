using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    // Sự kiện bảo quản PREMIS chỉ ghi thêm, không sửa không xoá nên không có trường xoá mềm; Id long vì mỗi lần nạp ghi nhiều dòng
    [Table(nameof(PreservationEvent), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(DossierId), nameof(EventDate), Name = $"IX_{nameof(PreservationEvent)}_{nameof(DossierId)}_{nameof(EventDate)}")]
    public class PreservationEvent
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long Id { get; set; }
        // Mã sự kiện ghi trong PREMIS của gói AIP, giữ nguyên qua mọi lần dựng lại
        public Guid EventId { get; set; } = Guid.NewGuid();
        public int DossierId { get; set; }
        public int ObjectType { get; set; }
        public int ObjectId { get; set; }
        [MaxLength(PreservationEventConst.EVENT_TYPE_MAX_LENGTH)]
        public string EventType { get; set; } = String.Empty;
        [MaxLength(PreservationEventConst.DETAIL_MAX_LENGTH)]
        public string? Detail { get; set; }
        public int Outcome { get; set; }
        // Null là hệ thống làm
        [MaxLength(450)]
        public string? AgentUserId { get; set; }
        public DateTime EventDate { get; set; }
    }
}
