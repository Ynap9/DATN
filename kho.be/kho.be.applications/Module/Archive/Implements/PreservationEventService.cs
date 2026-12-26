using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Dtos.PreservationEvent;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.applications.Module.Auth.Interfaces;
using kho.be.domain.Module.Archive.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using kho.be.shared.HttpRequest.BaseRequest;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace kho.be.applications.Module.Archive.Implements
{
    public class PreservationEventService : BaseService, IPreservationEventService
    {
        private readonly IPermissionService _permissionService;

        public PreservationEventService(KhoDbContext khoDbContext, IMapper mapper, ILogger<PreservationEventService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IPermissionService permissionService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _permissionService = permissionService;
        }

        // Thêm một sự kiện; không SaveChanges, người gọi lưu cùng việc của mình để việc lỗi thì sự kiện cũng không có.
        // eventId, eventDate chỉ truyền khi sự kiện đã ghi trước vào PREMIS của gói AIP, để hai nơi trùng nhau
        public void Add(int dossierId, int objectType, int objectId, string eventType, string? detail, int outcome, string? agentUserId,
            Guid? eventId = null, DateTime? eventDate = null)
        {
            _khoDbContext.PreservationEvents.Add(new PreservationEvent
            {
                EventId = eventId ?? Guid.NewGuid(),
                DossierId = dossierId,
                ObjectType = objectType,
                ObjectId = objectId,
                EventType = eventType,
                Detail = detail,
                Outcome = outcome,
                AgentUserId = agentUserId,
                EventDate = eventDate ?? GetVietnamTime(),
            });
        }

        // Sự kiện của hồ sơ và các văn bản của nó, mới → cũ; lọc theo loại sự kiện và phạm vi hồ sơ / tài liệu
        public PagingResult<ViewPreservationEventDto> FindByDossier(FindPagingPreservationEventDto dto)
        {
            _logger.LogInformation($"{nameof(FindByDossier)} dto={JsonSerializer.Serialize(dto)}");
            _permissionService.EnsureDossierVisible(getCurrentUserId(), dto.DossierId);
            var query = from e in _khoDbContext.PreservationEvents
                        join u in _khoDbContext.Users on e.AgentUserId equals u.Id into agents
                        from u in agents.DefaultIfEmpty()
                        from x in _khoDbContext.ArchiveDocuments.IgnoreQueryFilters()
                            .Where(x => e.ObjectType == PreservationEventConst.OBJECT_DOCUMENT && x.Id == e.ObjectId).DefaultIfEmpty()
                        where e.DossierId == dto.DossierId
                            && (string.IsNullOrEmpty(dto.EventType) || e.EventType == dto.EventType)
                            && (dto.Scope == PreservationEventConst.SCOPE_ALL
                                || (dto.Scope == PreservationEventConst.SCOPE_DOSSIER && e.ObjectType == PreservationEventConst.OBJECT_DOSSIER)
                                || (dto.Scope == PreservationEventConst.SCOPE_DOCUMENT && e.ObjectType == PreservationEventConst.OBJECT_DOCUMENT))
                        orderby e.EventDate descending, e.Id descending
                        select new ViewPreservationEventDto
                        {
                            Id = e.Id,
                            EventDate = e.EventDate,
                            EventType = e.EventType,
                            ObjectType = e.ObjectType,
                            ObjectId = e.ObjectId,
                            // Văn bản ghi theo số thứ tự trong hồ sơ: "Văn bản .<OrderNo>"
                            ObjectLabel = e.ObjectType == PreservationEventConst.OBJECT_DOSSIER
                                ? PreservationEventConst.OBJECT_LABEL_DOSSIER
                                : x != null
                                    ? PreservationEventConst.OBJECT_LABEL_DOCUMENT_ORDER_PREFIX + x.OrderNo.ToString()
                                    : PreservationEventConst.OBJECT_LABEL_DOCUMENT,
                            // Người làm đã xoá vẫn hiện tên vì bảng người dùng không lọc dòng xoá mềm
                            AgentName = u != null ? u.FullName : PreservationEventConst.AGENT_SYSTEM,
                            Detail = e.Detail,
                            Outcome = e.Outcome,
                        };
            var items = query.Paging(dto).ToList();
            var total = query.Count();
            foreach (var item in items)
            {
                item.Label = PreservationEventConst.TYPE_LABELS.GetValueOrDefault(item.EventType, item.EventType);
            }
            return new PagingResult<ViewPreservationEventDto> { Items = items, TotalItems = total };
        }
    }
}
