using kho.be.shared.Constants.Db;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace kho.be.domain.Module.DigitalSignature.Entities
{
    [Table(nameof(Template), Schema = DbSchemas.KySo)]
    [Index(nameof(Id), IsUnique = false, Name = $"IX_{nameof(Template)}")]
    public class Template : ISoftDelted
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(250)]
        public string Name { get; set; } = String.Empty;
        public string? Description { get; set; }
        public int Kind { get; set; } = TemplateConst.KIND_STANDARD;
        [MaxLength(500)]
        public string? SigningReason { get; set; }
        [MaxLength(500)]
        public string? SigningLocation { get; set; }
        [MaxLength(1000)]
        public string? StampImageObjectKey { get; set; }
        [MaxLength(1000)]
        public string? WetSignatureImageObjectKey { get; set; }
        public bool IsShowDigitalSignature { get; set; } = true;
        public bool IsDigitalSignatureInImage { get; set; }
        public bool AllowSigningSignedPdf { get; set; }
        public int StampIntensity { get; set; } = TemplateConst.DEFAULT_INTENSITY;
        public int WetSignatureIntensity { get; set; } = TemplateConst.DEFAULT_INTENSITY;
        public int WetSignatureStrokeWidth { get; set; } = TemplateConst.DEFAULT_STROKE_WIDTH;
        [MaxLength(7)]
        public string DigitalSignatureColor { get; set; } = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_COLOR;
        [MaxLength(100)]
        public string DigitalSignatureFont { get; set; } = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT;
        public double DigitalSignatureFontSize { get; set; } = TemplateConst.DEFAULT_DIGITAL_SIGNATURE_FONT_SIZE;
        [MaxLength(7)]
        public string? WetSignatureColor { get; set; }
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
