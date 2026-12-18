using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(AccessionPackage), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(AccessionPackage)}")]
    [Index(nameof(AccessionId), IsUnique = false, Name = $"IX_{nameof(AccessionPackage)}_{nameof(AccessionId)}")]
    public class AccessionPackage : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int AccessionId { get; set; }
        [MaxLength(ArchiveConst.FILE_NAME_MAX_LENGTH)]
        public string FileName { get; set; } = String.Empty;
        [MaxLength(ArchiveConst.OBJECT_KEY_MAX_LENGTH)]
        public string ObjectKey { get; set; } = String.Empty;
        public long Size { get; set; }
        public int SortOrder { get; set; }
        public int Status { get; set; }
        public int? DossierId { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? ModifiedBy { get; set; }
        public DateTime? ModifiedDate { get; set; }
        public DateTime? DeletedDate { get; set; }
        public bool Deleted { get; set; }
        public string? DeletedBy { get; set; }
    }
}
