using kho.be.applications.Base.Dtos.DataReader;

namespace kho.be.applications.Base.Interfaces.External.Storage
{
    public interface ISampleFileExternal
    {
        ExportFileDto ReadSigningSampleFile();
    }
}
