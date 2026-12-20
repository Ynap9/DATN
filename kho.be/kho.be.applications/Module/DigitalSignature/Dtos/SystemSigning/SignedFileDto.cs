namespace kho.be.applications.Module.DigitalSignature.Dtos.SystemSigning
{
    // Bản đã ký giao cho đối tượng nghiệp vụ
    public class SignedFileDto
    {
        public int SigningBatchId { get; set; }
        public int SigningBatchFileId { get; set; }
        public string SignedObjectKey { get; set; } = String.Empty;
        public string SignedSha256 { get; set; } = String.Empty;
        public string? CertificateSubject { get; set; }
        public string? SignedBy { get; set; }
    }
}
