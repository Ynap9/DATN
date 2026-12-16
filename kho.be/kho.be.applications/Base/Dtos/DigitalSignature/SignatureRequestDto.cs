namespace kho.be.applications.Base.Dtos.DigitalSignature
{
    public class SignatureRequestDto
    {
        public string RequestId { get; set; } = String.Empty;
        public string DataBase64 { get; set; } = String.Empty;
    }
}
