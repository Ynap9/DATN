namespace kho.be.applications.Base.Dtos.DigitalSignature
{
    public class SignatureReportDto
    {
        public int Index { get; set; }
        public string? SubFilter { get; set; }
        public string? ClaimedSignedAt { get; set; }
        public string? SignerName { get; set; }
        public string? SignerOrganization { get; set; }
        public string? SerialNumber { get; set; }
        public string? Issuer { get; set; }
        public int? KeyBits { get; set; }
        // Hạn chứng thư người ký, để kiểm chữ ký định kỳ báo sắp hết hạn và ký lại trước khi hết hiệu lực
        public DateTime? CertificateNotAfterUtc { get; set; }
        public DateTime? TimestampUtc { get; set; }
        public string PadesLevel { get; set; } = string.Empty;
        public bool SigningTimeAttributePresent { get; set; }
        public int Conclusion { get; set; }
        public List<SignatureConditionDto> Conditions { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }

    public class SignatureConditionDto
    {
        public int Code { get; set; }
        public int Status { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
