using kho.be.applications.Base.Dtos.DataReader;
using kho.be.applications.Module.Core.Dtos.Dashboard;

namespace kho.be.applications.Module.Core.Interfaces
{
    public interface IDashboardService
    {
        DashboardSummaryDto FindSummary();
        List<DashboardAttentionDto> FindAttention();
        DashboardActivityDto FindActivity(DashboardPeriodDto dto);
        ExportFileDto ExportStatistics(DashboardPeriodDto dto);
    }
}
