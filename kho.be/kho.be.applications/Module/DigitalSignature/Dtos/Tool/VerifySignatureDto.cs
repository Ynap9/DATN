using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.DigitalSignature.Dtos.Tool
{
    public class VerifySignatureDto
    {
        public IFormFile File { get; set; } = null!;
    }
}
