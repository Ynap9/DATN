using kho.be.applications.Base.Dtos.Health;

namespace kho.be.applications.Module.Core.Interfaces
{
    public interface ISystemHealthService
    {
        Task<SystemHealthDto> Check();
    }
}
