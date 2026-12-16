using kho.be.applications.Base.Dtos.DigitalSignature;

namespace kho.be.applications.Module.DigitalSignature.Dtos.Tool
{
    public class VerifySignatureResultDto
    {
        public string FileName { get; set; } = String.Empty;
        public long SizeBytes { get; set; }
        public string Sha256 { get; set; } = String.Empty;
        public string? Message { get; set; }
        public List<SignatureReportDto> Reports { get; set; } = new();
    }
}
