using sh.be.applications.Base.Dtos.Health;

namespace sh.be.applications.Module.Core.Interfaces.Services
{
    public interface ISystemHealthService
    {
        Task<SystemHealthDto> Check();
    }
}
