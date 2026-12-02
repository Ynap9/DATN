namespace sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public class GetListProjectSigningDocumentDto
    {
        public int SubmissionId { get; set; }
        public string FileName { get; set; } = String.Empty;
        public string FileUrl { get; set; } = String.Empty;
        public string Box { get; set; } = String.Empty;
        public string ProfileRange { get; set; } = String.Empty;
    }
}
