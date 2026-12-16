namespace kho.be.applications.Base.Dtos.DigitalSignature
{
    public class DssEvidenceDto
    {
        public List<byte[]> Certificates { get; set; } = [];
        public List<byte[]> Ocsps { get; set; } = [];
        public List<byte[]> Crls { get; set; } = [];
        public DateTime? SignerOcspProducedAtUtc { get; set; }
    }
}
