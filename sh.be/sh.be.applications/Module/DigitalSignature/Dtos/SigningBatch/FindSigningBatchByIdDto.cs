namespace sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public class FindSigningBatchByIdDto
    {
        public int Id { get; set; }
        public int TemplateId { get; set; }
        public int? ProjectId { get; set; }
        public string? ProjectName { get; set; }
        public string? SignedFolderName { get; set; }
        public string? CertificateThumbprint { get; set; }
        public string? CertificateSerialNumber { get; set; }
        public string? CertificateSubject { get; set; }
        public string? CertificateIssuer { get; set; }
        public int Status { get; set; }
        public int TotalFiles { get; set; }
        public int SignedFiles { get; set; }
        public int FailedFiles { get; set; }
        public string? StopReason { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public DateTime? CreatedDate { get; set; }
        public List<SkippedFileDto> SkippedFiles { get; set; } = new();
    }
}
