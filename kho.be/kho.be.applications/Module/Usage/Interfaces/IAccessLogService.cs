using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Usage.Dtos.AccessLog;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Usage.Interfaces
{
    public interface IAccessLogService
    {
        void Add(int action, int dossierId, int? documentId = null);
        PagingResult<ViewAccessLogDto> FindPaging(FindPagingAccessLogDto dto);
        List<AccessLogUserDto> FindUsers();
        ExportFileDto Export(FindPagingAccessLogDto dto);
    }
}
