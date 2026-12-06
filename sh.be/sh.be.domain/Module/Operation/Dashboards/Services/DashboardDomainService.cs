using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Operation.Dashboards.Services
{
    public static class DashboardDomainService
    {
        // Mỗi người một vai: trang chủ Admin cho Admin / SuperAdmin, trang chủ Leader / Data / QA cho đúng vai đó
        public static void EnsureRole(List<string> roleNames, string dashboardRole)
        {
            var isAllowed = dashboardRole == RoleConstants.ROLE_ADMIN ? PermissionDomainService.IsAdmin(roleNames) : roleNames.Contains(dashboardRole);
            if (!isAllowed)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, DashboardConst.ROLE_MISMATCH_MESSAGE);
            }
        }

        // Leader lọc một dự án thì dự án đó phải nằm trong các cặp mình đang là Leader
        public static void EnsureProjectInScope(List<int> scopeProjectIds, int? projectId)
        {
            if (projectId.HasValue && !scopeProjectIds.Contains(projectId.Value))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            }
        }

        // Đã bị trả đủ số lần cho phép: bị trả thêm một lần nữa là văn bản rời người nhập, về pool
        public static bool IsOneReturnFromPool(int returnCount)
        {
            return returnCount >= AssignmentConst.ENTRY_RETURNS_BEFORE_POOL;
        }

        // Nhóm trạng thái không chồng nhau, cộng lại bằng tổng: chưa kiểm, bị trả (còn / không còn người giữ Data), QA đạt, chờ QA (dự án có QA),
        // đã kiểm ở dự án không QA
        public static DashboardDocumentGroups SummarizeDocuments(List<DashboardDocumentCount> counts)
        {
            var notChecked = counts.Where(c => c.StatusCheck == SubmissionConst.NOT_CHECKED).ToList();
            var returned = counts.Where(c => c.StatusCheck == SubmissionConst.RETURNED).ToList();
            var checkedCounts = counts.Where(c => c.StatusCheck == SubmissionConst.CHECKED).ToList();
            var qaPassed = checkedCounts.Where(c => c.StatusQa == SubmissionConst.QA_PASSED).ToList();
            var notPassed = checkedCounts.Where(c => c.StatusQa != SubmissionConst.QA_PASSED).ToList();

            return new DashboardDocumentGroups(
                Total: counts.Sum(c => c.Count),
                NotChecked: notChecked.Sum(c => c.Count),
                Unassigned: notChecked.Where(c => !c.HasDataHolder).Sum(c => c.Count),
                Returned: returned.Sum(c => c.Count),
                ReturnedHeld: returned.Where(c => c.HasDataHolder).Sum(c => c.Count),
                ReturnedPool: returned.Where(c => !c.HasDataHolder).Sum(c => c.Count),
                Checked: checkedCounts.Sum(c => c.Count),
                QaPassed: qaPassed.Sum(c => c.Count),
                WaitingQa: notPassed.Where(c => c.IsQaEnabled).Sum(c => c.Count),
                CheckedNoQa: notPassed.Where(c => !c.IsQaEnabled).Sum(c => c.Count));
        }

        // Phần trăm 2 số lẻ; tổng bằng 0 thì 0
        public static decimal ToPercent(int value, int total)
        {
            return total == 0 ? 0 : Math.Round(value * 100m / total, 2);
        }

        // Tỷ lệ 2 số lẻ; không có mẫu thì null (khác 0%)
        public static decimal? ToRate(int value, int total)
        {
            return total == 0 ? null : Math.Round(value * 100m / total, 2);
        }

        // Chênh lệch % so với kỳ trước; kỳ trước không có số thì null
        public static decimal? CalculateDeltaPercent(int current, int previous)
        {
            return previous == 0 ? null : Math.Round((current - previous) * 100m / previous, 2);
        }

        public static decimal? CalculateDeltaPoints(decimal? current, decimal? previous)
        {
            return current.HasValue && previous.HasValue ? current.Value - previous.Value : null;
        }

        // Số ngày còn lại để kiểm hết theo tốc độ kỳ đang xem: làm tròn lên (tổng − đã kiểm) / (số kiểm trong kỳ / số ngày của kỳ);
        // kỳ không kiểm được văn bản nào hoặc đã kiểm hết thì null
        public static int? CalculateEtaDays(int total, int checkedCount, int checkedInPeriod, int periodDays)
        {
            if (checkedInPeriod == 0 || checkedCount >= total)
            {
                return null;
            }
            return (int)Math.Ceiling((decimal)(total - checkedCount) * periodDays / checkedInPeriod);
        }

        // Trung bình văn bản kiểm xong mỗi ngày lịch của kỳ (cả ngày không làm), 1 số lẻ; cùng tốc độ dùng để dự báo ngày kiểm xong
        public static decimal CalculateAveragePerDay(int checkedInPeriod, int periodDays)
        {
            return periodDays <= 0 ? 0 : Math.Round((decimal)checkedInPeriod / periodDays, 1);
        }

        // Kỳ trước = khoảng cùng độ dài nằm ngay trước từ ngày
        public static (DateTime FromDate, DateTime ToDate) ResolvePreviousRange(DateTime fromDate, DateTime toDate)
        {
            var periodDays = (toDate.Date - fromDate.Date).Days + 1;
            return (fromDate.Date.AddDays(-periodDays), fromDate.Date.AddDays(-1));
        }

        // Luỹ kế theo ngày từ ngày của lượt gần nhất: văn bản không có ngày (không có log) tính từ đầu, ngày cuối kỳ bằng tổng hiện tại
        // khi đến ngày là hôm nay
        public static List<int> Accumulate(Dictionary<DateTime, int> countByDay, int undatedCount, DateTime fromDate, DateTime toDate)
        {
            var running = undatedCount + countByDay.Where(c => c.Key < fromDate.Date).Sum(c => c.Value);
            List<int> cumulative = [];
            for (var day = fromDate.Date; day <= toDate.Date; day = day.AddDays(1))
            {
                running += countByDay.GetValueOrDefault(day);
                cumulative.Add(running);
            }
            return cumulative;
        }

        // Chỉ xét dự án Đang triển khai / Đang nghiệm thu / Hết hạn: quá hạn = hết hạn hoặc quá hạn khi đang nghiệm thu, sắp hết hạn = còn trong số ngày báo trước
        public static DashboardDeadlineSummary SummarizeDeadlines(List<Project> projects, DateTime today, int warningDays)
        {
            var classified = projects
                .Where(p => ProjectConst.DEADLINE_STATUSES.Contains(p.Status))
                .Select(p => (Type: ProjectDomainService.ClassifyDeadline(p, today, warningDays),
                    DaysLeft: p.EndedAt.HasValue ? ProjectDomainService.CalculateDeadlineDaysLeft(p.EndedAt.Value, today) : 0))
                .ToList();
            var overdue = classified
                .Where(c => c.Type is ProjectDeadlineConst.NOTIFICATION_EXPIRED or ProjectDeadlineConst.NOTIFICATION_ACCEPTING_OVERDUE)
                .ToList();
            var warning = classified.Where(c => c.Type == ProjectDeadlineConst.NOTIFICATION_WARNING).ToList();

            return new DashboardDeadlineSummary(
                OverdueCount: overdue.Count,
                MaxOverdueDays: overdue.Count == 0 ? null : overdue.Max(c => Math.Max(0, -c.DaysLeft)),
                WarningCount: warning.Count,
                MinDaysLeft: warning.Count == 0 ? null : warning.Min(c => c.DaysLeft));
        }

        // Dự án Hết hạn vẫn liệt kê ở màn Chi phí nhưng không có tiền
        public static bool IsCostCounted(int projectStatus)
        {
            return DashboardConst.COST_PROJECT_STATUSES.Contains(projectStatus);
        }

        // Cộng tiền các dòng tiền công của dự án được tính tiền; giá công ty null khi không dòng nào có giá công ty. Chênh lệch = giá công ty − thực
        // nhận chỉ trên dòng có giá công ty, vì thực nhận được đặt khi chưa có giá công ty
        public static CostTotal SumCost(List<CostLine> lines)
        {
            var counted = lines.Where(l => IsCostCounted(l.ProjectStatus)).ToList();
            var companyLines = counted.Where(l => l.CompanyAmount.HasValue).ToList();
            var actualAmount = counted.Sum(l => l.ActualAmount);
            if (companyLines.Count == 0)
            {
                return new CostTotal(actualAmount, null, null);
            }
            var companyAmount = companyLines.Sum(l => l.CompanyAmount!.Value);
            return new CostTotal(actualAmount, companyAmount, companyAmount - companyLines.Sum(l => l.ActualAmount));
        }

        public static void EnsureCostPageSize(int pageSize)
        {
            if (pageSize <= 0 || pageSize > DashboardConst.COST_MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, DashboardConst.COST_PAGE_SIZE_MESSAGE);
            }
        }

        // Không gửi giai đoạn = cả bốn giai đoạn
        public static List<int> ResolveCostStatuses(List<int>? statuses)
        {
            if (statuses == null || statuses.Count == 0)
            {
                return ProjectConst.STATUSES.ToList();
            }
            if (statuses.Any(s => !ProjectConst.STATUSES.Contains(s)))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, DashboardConst.COST_STATUS_MESSAGE);
            }
            return statuses.Distinct().ToList();
        }

        public static void EnsureCostRole(string? role, bool isRequired)
        {
            if ((role == null && isRequired) || (role != null && role is not (RoleConstants.ROLE_DATA or RoleConstants.ROLE_QA)))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, DashboardConst.COST_ROLE_MESSAGE);
            }
        }
    }

    public record CostLine(int ProjectStatus, decimal ActualAmount, decimal? CompanyAmount);

    public record CostTotal(decimal ActualAmount, decimal? CompanyAmount, decimal? Difference);

    public record DashboardDocumentCount(int StatusCheck, int StatusQa, bool IsQaEnabled, bool HasDataHolder, int Count);

    public record DashboardDocumentGroups(int Total, int NotChecked, int Unassigned, int Returned, int ReturnedHeld, int ReturnedPool, int Checked,
        int QaPassed, int WaitingQa, int CheckedNoQa);

    public record DashboardDeadlineSummary(int OverdueCount, int? MaxOverdueDays, int WarningCount, int? MinDaysLeft);
}
