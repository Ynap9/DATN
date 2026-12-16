using kho.be.applications.Base.Dtos.DataReader;

namespace kho.be.applications.Base.Interfaces.External.DataReader
{
    public interface IPackageFileInspectExternal
    {
        Task<PackageFileInspectDto> InspectAsync(Stream content, bool isPdf);
    }
}
