using sh.be.applications.Module.Operation.Dtos.Dashboard;

namespace sh.be.applications.Module.Operation.Interfaces.Queries
{
    public interface IDashboardCostQuery
    {
        Task<List<CostProjectDto>> FindProjects(int? projectId, string? keyword, List<int> statuses);
        Task<List<CostUnassignedDto>> FindUnassigned(int projectId);
        Task<List<CostHeldDto>> FindHeld(int? projectId, string? userId);
    }
}
