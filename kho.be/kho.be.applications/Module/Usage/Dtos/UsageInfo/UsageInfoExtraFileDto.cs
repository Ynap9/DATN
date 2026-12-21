using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageInfo
{
    public class UsageInfoExtraFileDto
    {
        public string ObjectKey { get; set; } = String.Empty;
        public string FileName { get; set; } = String.Empty;
    }
}
