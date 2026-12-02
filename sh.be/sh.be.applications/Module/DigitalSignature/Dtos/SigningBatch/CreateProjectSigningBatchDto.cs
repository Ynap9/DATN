namespace sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public class CreateProjectSigningBatchDto
    {
        public int ProjectId { get; set; }
        public int TemplateId { get; set; }
        public string? SignedFolderName { get; set; }
    }
}
