namespace kho.be.applications.Base.Dtos.DigitalSignature
{
    public class PackageSealDto
    {
        // Hồ sơ bằng chứng RFC 4998 dạng base64
        public string Evidence { get; set; } = String.Empty;
        public DateTime SealedDate { get; set; }
    }
}
