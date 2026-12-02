namespace sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public class GetListSigningBatchDto
    {
        public int Id { get; set; }
        public string? SignedFolderName { get; set; }
        public int TemplateId { get; set; }
        public string? TemplateName { get; set; }
        public string? ProjectName { get; set; }
        public string? CertificateSubject { get; set; }
        public int Status { get; set; }
        public int TotalFiles { get; set; }
        public int SignedFiles { get; set; }
        public int FailedFiles { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedByName { get; set; }
    }
}
