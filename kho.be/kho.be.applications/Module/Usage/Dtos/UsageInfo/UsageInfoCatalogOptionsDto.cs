using Microsoft.AspNetCore.Http;

namespace kho.be.applications.Module.Usage.Dtos.UsageInfo
{
    public class UsageInfoCatalogFieldDto
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
    }

    public class UsageInfoCatalogOptionsDto
    {
        public int MaxFields { get; set; }
        public List<UsageInfoCatalogFieldDto> Fields { get; set; } = [];
    }
}
