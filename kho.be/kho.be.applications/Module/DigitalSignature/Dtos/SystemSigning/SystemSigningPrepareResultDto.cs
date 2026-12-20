namespace kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning
{
    public class SystemSigningPrepareResultDto
    {
        public int SigningBatchId { get; set; }
        public int FileCount { get; set; }
        public int AlreadySignedCount { get; set; }
        public int UnreadableCount { get; set; }
        public string? Message { get; set; }
    }
}
