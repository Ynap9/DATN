using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Dtos.PackageSession;
using kho.be.shared.HttpRequest.BaseRequest;

namespace kho.be.applications.Module.Packaging.Interfaces
{
    public interface IPackageSessionService
    {
        ViewCreatePackageSessionDto Create(CreatePackageSessionDto dto);
        Task<ViewAddFilesPackageSessionDto> AddFiles(int id, AddFilesPackageSessionDto dto);
        PackageSessionProgressDto Start(int id);
        PackageSessionProgressDto GetProgress(int id);
        ViewPackageSessionResultDto GetResult(int id);
        PagingResult<GetListPackageDocumentDto> FindDocumentPaging(int id, FindPagingPackageDocumentDto dto);
        Task<PackageSessionProgressDto> Cancel(int id);
        Task VerifyFromJob(int id, string userId, IBackgroundTaskProgress progress);
        void FailInterruptedVerify(int id, string failReason);
    }
}
