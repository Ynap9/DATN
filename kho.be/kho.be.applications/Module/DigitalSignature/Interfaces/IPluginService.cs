using kho.be.applications.Base.Dtos.Storage;
using kho.be.applications.Module.DigitalSignature.Dtos.Plugin;

namespace kho.be.applications.Module.DigitalSignature.Interfaces
{
    public interface IPluginService
    {
        PluginVersionDto CheckVersion(CheckPluginVersionDto dto);
        PluginSetupDto GetSetup();
        PluginSetupFileDto GetSetupContent();
    }
}
