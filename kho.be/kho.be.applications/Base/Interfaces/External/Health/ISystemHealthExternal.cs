using kho.be.applications.Base.Dtos.Health;

namespace kho.be.applications.Base.Interfaces.External.Health
{
    public interface ISystemHealthExternal
    {
        Task<SystemHealthDto> CheckAsync();
    }
}
