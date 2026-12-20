namespace kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning
{
    public class CreateAccessionSigningBatchDto
    {
        public int AccessionId { get; set; }
        public int TemplateId { get; set; }
        public Guid RequestId { get; set; }
    }
}
