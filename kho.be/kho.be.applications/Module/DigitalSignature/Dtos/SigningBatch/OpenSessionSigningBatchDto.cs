namespace kho.be.applications.Module.DigitalSignature.Dtos.SigningBatch
{
    public class OpenSessionSigningBatchDto
    {
        public string CertificateBase64 { get; set; } = String.Empty;
        public bool IsOwnerConfirmed { get; set; }
    }
}
