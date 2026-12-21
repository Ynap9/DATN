using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public record PackageVerifyConfig(List<PackageVerifySchema> Schemas, Dictionary<string, HashSet<string>> CodesByGroup);
}
