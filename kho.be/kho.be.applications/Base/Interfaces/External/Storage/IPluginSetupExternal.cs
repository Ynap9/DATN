using kho.be.applications.Base.Dtos.Storage;

namespace kho.be.applications.Base.Interfaces.External.Storage
{
    public interface IPluginSetupExternal
    {
        IReadOnlyList<string> GetSupportedVersions();
        bool ExistsSetupFile();
        string GetSetupFileName();
        PluginSetupFileDto OpenSetupFile();
    }
}
