namespace kho.be.applications.Base.Dtos.DigitalSignature
{
    public class CrlResultDto
    {
        public byte[] Bytes { get; set; } = [];
        public DateTime ThisUpdateUtc { get; set; }
        public DateTime NextUpdateUtc { get; set; }
    }
}
