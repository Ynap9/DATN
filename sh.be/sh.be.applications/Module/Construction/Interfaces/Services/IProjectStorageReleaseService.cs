using sh.be.applications.Module.Construction.Dtos.Project;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Core.Entities;

namespace sh.be.applications.Module.Construction.Interfaces.Services
{
    public interface IProjectStorageReleaseService
    {
        Task<ViewProjectStorageReleasePreviewDto> Preview(int projectId);
        Task<ViewStartProjectStorageReleaseDto> Start(int projectId, StartProjectStorageReleaseDto dto);
        Task<ProjectStorageReleaseResultDto> RunFromJob(BackgroundTask backgroundTask, IBackgroundTaskProgress progress);
    }
}
