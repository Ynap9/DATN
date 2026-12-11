using kho.be.applications.Base.Dtos.SignalR;

namespace kho.be.applications.Module.Core.Interfaces
{
    public interface ISignalRService
    {
        SignalRConnectionDto CheckConnection();
        Task<SignalRPingDto> Ping();
    }
}
