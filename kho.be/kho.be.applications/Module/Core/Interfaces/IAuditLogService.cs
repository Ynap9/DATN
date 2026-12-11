using kho.be.applications.Module.Core.Dtos.AuditLog;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Core.Interfaces
{
    public interface IAuditLogService
    {
        PagingResult<ViewAuditLogDto> FindPaging(FindPagingAuditLogDto dto);
        FindAuditLogByIdDto FindById(long id);
        void Create(CreateAuditLogDto dto);
    }
}
