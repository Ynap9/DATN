using kho.be.applications.Base.Dtos.DataReader;
using kho.be.domain.Module.Packaging.Entities;

namespace kho.be.applications.Module.Packaging.Dtos.PackageSession
{
    public record PackageVerifySchema(int MetadataType, string Name, string XsdFileName, string MetadataFilePrefix, List<PackageSchemaField> Fields);
}
