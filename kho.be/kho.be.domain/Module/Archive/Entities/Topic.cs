using Microsoft.EntityFrameworkCore;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.Archive.Entities
{
    [Table(nameof(Topic), Schema = DbSchemas.BaoQuan)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(Topic)}")]
    [Index(nameof(Name), IsUnique = true, Name = UniqueNameIndexName)]
    public class Topic : ISoftDelted
    {
        public const string UniqueNameIndexName = $"IX_{nameof(Topic)}_{nameof(Name)}";

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(TopicConst.NAME_MAX_LENGTH)]
        public string Name { get; set; } = String.Empty;
        [MaxLength(TopicConst.DESCRIPTION_MAX_LENGTH)]
        public string? Description { get; set; }
        // Trưng bày cho độc giả: chỉ hiện hồ sơ của chuyên đề đã công bố từ mục lục trở lên; khoanh vùng null = cả hai
        public bool IsPublic { get; set; }
        public int? NationalityScope { get; set; }
        public int? OrganizationScope { get; set; }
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
