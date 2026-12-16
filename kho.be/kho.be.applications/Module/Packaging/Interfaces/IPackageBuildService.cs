using kho.be.applications.Module.Core.Interfaces;
using kho.be.applications.Module.Packaging.Dtos.PackageBuild;

namespace kho.be.applications.Module.Packaging.Interfaces
{
    public interface IPackageBuildService
    {
        Task<PackageBuildProgressDto> Build(int id, BuildPackageSessionDto dto);
        PackageBuildProgressDto GetBuildProgress(int id);
        List<GetListPackageBuildDto> GetPackages(int id);
        Task BuildFromJob(int id, string userId, IBackgroundTaskProgress progress);
        void FailInterruptedBuild(int id, string failReason);
    }
}
