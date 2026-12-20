namespace kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning
{
    public class CreateSystemSigningBatchDto
    {
        public int TemplateId { get; set; }
        public string? SignedFolderName { get; set; }
        public List<SystemSigningSourceDto> Sources { get; set; } = [];
    }
}
