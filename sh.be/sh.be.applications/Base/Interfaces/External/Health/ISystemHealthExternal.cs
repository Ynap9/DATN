using sh.be.applications.Base.Dtos.Health;

namespace sh.be.applications.Base.Interfaces.External.Health
{
    public interface ISystemHealthExternal
    {
        Task<SystemHealthDto> CheckAsync();
    }
}
