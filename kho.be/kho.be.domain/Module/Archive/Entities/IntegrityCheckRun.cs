using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(IntegrityCheckRun), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(IntegrityCheckRun)}")]
    [Index(nameof(PlanId), IsUnique = false, Name = $"IX_{nameof(IntegrityCheckRun)}_{nameof(PlanId)}")]
    [Index(nameof(FondsId), nameof(Status), IsUnique = false, Name = $"IX_{nameof(IntegrityCheckRun)}_{nameof(FondsId)}_{nameof(Status)}")]
    public class IntegrityCheckRun : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int PlanId { get; set; }
        public int FondsId { get; set; }
        // Thiết bị / địa chỉ thiết bị lưu trữ, in vào ô "Địa chỉ tra tìm thiết bị lưu trữ" của biên bản
        [MaxLength(IntegrityCheckConst.DEVICE_MAX_LENGTH)]
        public string Device { get; set; } = String.Empty;
        public int Status { get; set; }
        public int? BackgroundTaskId { get; set; }
        public DateTime? StartedDate { get; set; }
        public DateTime? FinishedDate { get; set; }
        public int DossierCount { get; set; }
        public int DocumentCount { get; set; }
        public int ErrorCount { get; set; }
        // Hồ sơ cuối đã kiểm xong: tác vụ chạy lại sau lỗi tạm thời tiếp từ hồ sơ sau nó, không ghi lỗi / sự kiện hai lần
        public int? LastDossierId { get; set; }
        // Đề xuất phương án khắc phục của biên bản
        [MaxLength(IntegrityCheckConst.PROPOSAL_MAX_LENGTH)]
        public string? Proposal { get; set; }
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
