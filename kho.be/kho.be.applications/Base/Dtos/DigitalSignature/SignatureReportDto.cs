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
        public DateTime? CertificateNotAfterUtc { get; set; }
        public DateTime? TimestampUtc { get; set; }
        // Hạn chứng thư máy TSA của dấu thời gian mới nhất phủ chữ ký (của chữ ký hoặc dấu thời gian lưu trữ): sau mốc này phải gia hạn
        public DateTime? ProtectedUntilUtc { get; set; }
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
