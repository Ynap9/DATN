using sh.be.shared.Constants.DigitalSignature;

namespace sh.be.applications.Module.DigitalSignature.Dtos.Template
{
    public class CreateTemplateDto
    {
        public string Name { get; set; } = String.Empty;
        public string? Description { get; set; }
        public int Kind { get; set; } = TemplateConst.KIND_STANDARD;
    }
}
