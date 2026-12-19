using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.Usage;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Usage.Entities
{
    // Một hồ sơ của đề xuất: mức / khoanh vùng cũ lúc đề xuất và mới; Applied = đã áp lúc duyệt, bỏ qua thì ghi lý do ở SkipReason
    [Table(nameof(PublishRequestDossier), Schema = DbSchemas.SuDung)]
    [Index(nameof(RequestId), nameof(DossierId), IsUnique = true, Name = $"IX_{nameof(PublishRequestDossier)}_{nameof(RequestId)}_{nameof(DossierId)}")]
    [Index(nameof(DossierId), IsUnique = false, Name = $"IX_{nameof(PublishRequestDossier)}_{nameof(DossierId)}")]
    public class PublishRequestDossier
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int RequestId { get; set; }
        public int DossierId { get; set; }
        public int OldLevel { get; set; }
        public int NewLevel { get; set; }
        public int? OldNationalityScope { get; set; }
        public int? NewNationalityScope { get; set; }
        public int? OldOrganizationScope { get; set; }
        public int? NewOrganizationScope { get; set; }
        public bool Applied { get; set; }
        [MaxLength(PublishConst.SKIP_REASON_MAX_LENGTH)]
        public string? SkipReason { get; set; }
    }
}
