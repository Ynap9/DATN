using kho.be.applications.Module.Archive.Dtos.PreservationEvent;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Archive.Interfaces
{
    public interface IPreservationEventService
    {
        void Add(int dossierId, int objectType, int objectId, string eventType, string? detail, int outcome, string? agentUserId,
            Guid? eventId = null, DateTime? eventDate = null);
        PagingResult<ViewPreservationEventDto> FindByDossier(FindPagingPreservationEventDto dto);
    }
}
