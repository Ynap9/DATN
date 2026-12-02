namespace sh.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public class GetListSignableProjectDto
    {
        public int ProjectId { get; set; }
        public string Name { get; set; } = String.Empty;
        public int Status { get; set; }
        public bool IsQaEnabled { get; set; }
        public int TotalDocuments { get; set; }
        public int SignedDocuments { get; set; }
        public int PendingDocuments { get; set; }
        public int PendingFiles { get; set; }
        public int NotReadyDocuments { get; set; }
    }
}
