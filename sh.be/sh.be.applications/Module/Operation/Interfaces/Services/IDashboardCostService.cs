using sh.be.applications.Module.Operation.Dtos.Dashboard;

namespace sh.be.applications.Module.Operation.Interfaces.Services
{
    public interface IDashboardCostService
    {
        Task<ViewCostSummaryDto> FindSummary();
        Task<ViewCostProjectPagingDto> FindProjects(FindCostProjectsDto dto);
        Task<ViewCostProjectDto> FindProject(int projectId);
        Task<ViewCostUserPagingDto> FindUsers(FindCostUsersDto dto);
        Task<ViewCostUserDto> FindUser(string userId, FindCostUserDto dto);
    }
}
