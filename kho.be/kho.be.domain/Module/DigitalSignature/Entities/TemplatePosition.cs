using kho.be.shared.Constants.Db;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.DigitalSignature.Entities
{
    [Table(nameof(TemplatePosition), Schema = DbSchemas.KySo)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(TemplatePosition)}")]
    [Index(nameof(TemplateId), Name = $"IX_{nameof(TemplatePosition)}_{nameof(TemplateId)}")]
    public class TemplatePosition : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public int TemplateId { get; set; }
        public int Kind { get; set; }
        public int PageNumber { get; set; } = 1;
        public double XRatio { get; set; }
        public double YRatio { get; set; }
        public double WidthRatio { get; set; }
        public double HeightRatio { get; set; }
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
