using Microsoft.AspNetCore.Http;

namespace sh.be.applications.Module.DigitalSignature.Dtos.Tool
{
    public class VerifySignatureDto
    {
        public IFormFile File { get; set; } = null!;
    }
}
