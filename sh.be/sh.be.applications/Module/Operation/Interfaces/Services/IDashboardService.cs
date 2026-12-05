using sh.be.applications.Module.Operation.Dtos.Dashboard;

namespace sh.be.applications.Module.Operation.Interfaces.Services
{
    public interface IDashboardService
    {
        Task<ViewAdminDashboardDto> FindAdmin(FindDashboardDto dto);
        Task<ViewLeaderDashboardDto> FindLeader(FindLeaderDashboardDto dto);
        Task<ViewDataDashboardDto> FindData(FindDashboardDto dto);
        Task<ViewQaDashboardDto> FindQa(FindDashboardDto dto);
    }
}
