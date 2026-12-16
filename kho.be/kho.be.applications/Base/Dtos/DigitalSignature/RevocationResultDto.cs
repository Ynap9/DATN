namespace kho.be.applications.Base.Dtos.DigitalSignature
{
    public class RevocationResultDto
    {
        public int Status { get; set; }
        public DateTime ProducedAtUtc { get; set; }
        public DateTime ThisUpdateUtc { get; set; }
        public DateTime NextUpdateUtc { get; set; }
        public byte[] ResponseBytes { get; set; } = [];
    }
}
