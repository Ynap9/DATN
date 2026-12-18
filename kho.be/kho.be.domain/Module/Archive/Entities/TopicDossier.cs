using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(TopicDossier), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(TopicDossier)}")]
    [Index(nameof(TopicId), nameof(DossierId), IsUnique = true, Name = UniqueTopicDossierIndexName)]
    [Index(nameof(DossierId), IsUnique = false, Name = $"IX_{nameof(TopicDossier)}_{nameof(DossierId)}")]
    public class TopicDossier : ISoftDelted
    {
        public const string UniqueTopicDossierIndexName = $"IX_{nameof(TopicDossier)}_{nameof(TopicId)}_{nameof(DossierId)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int TopicId { get; set; }
        public int DossierId { get; set; }
        [MaxLength(450)]
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        [MaxLength(450)]
        public string? DeletedBy { get; set; }
    }
}
