using kho.be.applications.Base.Dtos.SignalR;

namespace kho.be.applications.Base.Interfaces.External.SignalR
{
    public interface ISignalRExternal
    {
        SignalRConnectionDto CheckConnection();
        int CountUserConnections(string userId);
        Task SendToUserAsync(string userId, string eventName, object payload);
    }
}
