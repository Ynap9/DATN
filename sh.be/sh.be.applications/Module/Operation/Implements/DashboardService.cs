using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Module.Construction.Interfaces.Queries;
using sh.be.applications.Module.Operation.Dtos.Dashboard;
using sh.be.applications.Module.Operation.Dtos.Wage;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.applications.Module.Operation.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.Dashboards.Services;
using sh.be.domain.Module.Operation.Wages.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Operation;
using System.Text.Json;

namespace sh.be.applications.Module.Operation.Implements
{
    public class DashboardService : BaseService, IDashboardService
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly ProjectConfigDomainService _projectConfigDomainService;
        private readonly ISubmissionQuery _submissionQuery;
        private readonly IDashboardQuery _dashboardQuery;
        private readonly IWageQuery _wageQuery;
        private readonly IAiUsageQuery _aiUsageQuery;

        public DashboardService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<DashboardService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IRoleRepository roleRepository, IProjectRepository projectRepository, ProjectConfigDomainService projectConfigDomainService, ISubmissionQuery submissionQuery,
            IDashboardQuery dashboardQuery, IWageQuery wageQuery, IAiUsageQuery aiUsageQuery
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _roleRepository = roleRepository;
            _projectRepository = projectRepository;
            _projectConfigDomainService = projectConfigDomainService;
            _submissionQuery = submissionQuery;
            _dashboardQuery = dashboardQuery;
            _wageQuery = wageQuery;
            _aiUsageQuery = aiUsageQuery;
        }

        private record DashboardOverview(DashboardDocumentGroups Groups, ViewDashboardProgressDto Progress, List<GetListDashboardDayDto> Days,
            ViewDashboardFirstPassDto FirstPass);

        private record WageTotal(decimal ActualAmount, decimal? CompanyAmount, int Quantity, int MemberCount);

        // Trang chủ Admin trên mọi dự án: trạng thái văn bản, tiến độ, sản lượng theo ngày, QA đạt lần đầu, tiền, người nhập nhiều nhất, cảnh báo
        public async Task<ViewAdminDashboardDto> FindAdmin(FindDashboardDto dto)
        {
            _logger.LogInformation($"{nameof(FindAdmin)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            DashboardDomainService.EnsureRole(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId), RoleConstants.ROLE_ADMIN);
            var today = GetVietnamTime().Date;
            var (fromDate, toDate) = SubmissionDomainService.NormalizeStatsDateRange(dto.FromDate, dto.ToDate, today);

            var overview = await BuildOverviewAsync(null, await _dashboardQuery.FindQaEnabledPairs(), fromDate, toDate, true);
            // Tiền chốt theo dự án Đang triển khai / Đang nghiệm thu / Đã xong / Lưu trữ, không tính dự án Hết hạn
            var moneyProjects = await _dashboardQuery.FindProjects(DashboardConst.COST_PROJECT_STATUSES.ToList(), null);
            var money = await SumWageAsync(moneyProjects, (_, _) => true);
            var topEntryUsers = (await _submissionQuery.FindEntryUserCounts(null, fromDate, toDate, null))
                .Where(u => u.UserId != null)
                .OrderByDescending(u => u.DocumentCount)
                .ThenBy(u => u.UserName)
                .Take(DashboardConst.TOP_LIMIT)
                .Select(u => new GetListDashboardEntryUserDto { UserId = u.UserId!, UserName = u.UserName, FullName = u.FullName, DocumentCount = u.DocumentCount })
                .ToList();
            var deadlines = await SummarizeDeadlinesAsync(null, today);
            var aiTokens = await _aiUsageQuery.FindTokenUsage(fromDate, toDate.AddDays(1));
            var aiTokenDays = aiTokens.Days.ToDictionary(d => d.Date);

            return new ViewAdminDashboardDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                Documents = ToDocumentsDto(overview.Groups),
                Progress = overview.Progress,
                Days = overview.Days,
                FirstPass = overview.FirstPass,
                Money = new ViewDashboardAdminMoneyDto { ActualAmount = money.ActualAmount, CompanyAmount = money.CompanyAmount },
                TopEntryUsers = topEntryUsers,
                Alerts = new ViewAdminDashboardAlertsDto
                {
                    OverdueProjects = new ViewDashboardOverdueDto { Count = deadlines.OverdueCount, MaxOverdueDays = deadlines.MaxOverdueDays },
                    WarningProjects = new ViewDashboardWarningDto { Count = deadlines.WarningCount, MinDaysLeft = deadlines.MinDaysLeft },
                    FailedTasksToday = await _dashboardQuery.CountFailedBackgroundTasks(today, today.AddDays(1)),
                    PoolDocuments = overview.Groups.ReturnedPool,
                },
                AiTokens = new ViewDashboardAiTokensDto
                {
                    InputTokens = aiTokens.InputTokens,
                    OutputTokens = aiTokens.OutputTokens,
                    TotalTokens = aiTokens.InputTokens + aiTokens.OutputTokens,
                    Calls = aiTokens.Calls,
                    ReadCount = aiTokens.ReadCount,
                    Days = EachDay(fromDate, toDate)
                        .Select(day => new GetListDashboardAiTokenDayDto
                        {
                            Date = day,
                            InputTokens = aiTokenDays.GetValueOrDefault(day)?.InputTokens ?? 0,
                            OutputTokens = aiTokenDays.GetValueOrDefault(day)?.OutputTokens ?? 0,
                            Calls = aiTokenDays.GetValueOrDefault(day)?.Calls ?? 0,
                        })
                        .ToList(),
                    Models = aiTokens.Models
                        .Select(m => new GetListDashboardAiTokenModelDto
                        {
                            AiModelId = m.AiModelId,
                            ModelName = m.ModelName ?? string.Format(DashboardConst.UNKNOWN_AI_MODEL_NAME_FORMAT, m.AiModelId),
                            ProviderName = m.ProviderName,
                            InputTokens = m.InputTokens,
                            OutputTokens = m.OutputTokens,
                            Calls = m.Calls,
                            ReadCount = m.ReadCount,
                        })
                        .OrderByDescending(m => m.InputTokens + m.OutputTokens)
                        .ThenBy(m => m.ModelName)
                        .ToList(),
                },
            };
        }

        // Trang chủ Leader trên các cặp mình đang là Leader (lọc được một dự án): như Admin nhưng tiền chỉ phần thực nhận của Data / QA các cặp đó
        public async Task<ViewLeaderDashboardDto> FindLeader(FindLeaderDashboardDto dto)
        {
            _logger.LogInformation($"{nameof(FindLeader)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            DashboardDomainService.EnsureRole(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId), RoleConstants.ROLE_LEADER);
            var today = GetVietnamTime().Date;
            var (fromDate, toDate) = SubmissionDomainService.NormalizeStatsDateRange(dto.FromDate, dto.ToDate, today);

            var leaderPairs = await _dashboardQuery.FindLeaderPairs(currentUserId);
            DashboardDomainService.EnsureProjectInScope(leaderPairs.Select(p => p.ProjectId).ToList(), dto.ProjectId);
            var scopePairs = leaderPairs.Where(p => dto.ProjectId == null || p.ProjectId == dto.ProjectId).ToList();
            var pairs = scopePairs.Select(p => new SubmissionPairDto { ProjectId = p.ProjectId, DocumentTypeId = p.DocumentTypeId }).ToList();
            var qaPairs = scopePairs.Where(p => p.IsQaEnabled).Select(p => new SubmissionPairDto { ProjectId = p.ProjectId, DocumentTypeId = p.DocumentTypeId }).ToList();
            var pairKeys = scopePairs.Select(p => (p.ProjectId, p.DocumentTypeId)).ToHashSet();
            var scopeProjectIds = scopePairs.Select(p => p.ProjectId).Distinct().ToList();

            var overview = await BuildOverviewAsync(pairs, qaPairs, fromDate, toDate, false);
            // Tiền tính mọi trạng thái dự án kể cả Hết hạn, mọi dòng Data / QA của các cặp đang xem, không có giá công ty
            var money = await SumWageAsync(await _dashboardQuery.FindProjects(null, scopeProjectIds),
                (projectId, member) => pairKeys.Contains((projectId, member.DocumentTypeId)));

            var pairMembers = (await _dashboardQuery.FindPairDataMembers(currentUserId))
                .Where(m => pairKeys.Contains((m.ProjectId, m.DocumentTypeId)))
                .GroupBy(m => m.UserId)
                .Select(g => g.First())
                .ToList();
            var memberIds = pairMembers.Select(m => m.UserId).ToList();
            var checkedCountByUserId = (await _submissionQuery.FindEntryUserCounts(pairs, fromDate, toDate, memberIds))
                .ToDictionary(u => u.UserId!, u => u.DocumentCount);
            var holdingByUserId = await _dashboardQuery.CountHoldingNotChecked(pairs, memberIds);
            var members = pairMembers
                .Select(m => new GetListDashboardMemberDto
                {
                    UserId = m.UserId,
                    UserName = m.UserName,
                    FullName = m.FullName,
                    CheckedCount = checkedCountByUserId.GetValueOrDefault(m.UserId),
                    HoldingNotChecked = holdingByUserId.GetValueOrDefault(m.UserId),
                })
                .OrderByDescending(m => m.CheckedCount)
                .ThenBy(m => m.FullName)
                .ToList();
            var deadlines = await SummarizeDeadlinesAsync(scopeProjectIds.ToHashSet(), today);

            return new ViewLeaderDashboardDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                Projects = leaderPairs
                    .GroupBy(p => p.ProjectId)
                    .Select(g => new GetListDashboardProjectDto { Id = g.Key, Name = g.First().ProjectName, IsQaEnabled = g.First().IsQaEnabled })
                    .ToList(),
                Documents = ToDocumentsDto(overview.Groups),
                Progress = overview.Progress,
                Days = overview.Days,
                FirstPass = overview.FirstPass,
                Money = new ViewDashboardLeaderMoneyDto { ActualAmount = money.ActualAmount, MemberCount = money.MemberCount },
                Members = members,
                TopWrongFields = await _submissionQuery.FindTopWrongFields(pairs, fromDate, toDate, null, null, DashboardConst.TOP_LIMIT),
                Alerts = new ViewLeaderDashboardAlertsDto
                {
                    PoolDocuments = overview.Groups.ReturnedPool,
                    UnassignedDocuments = overview.Groups.Unassigned,
                    WarningProjects = new ViewDashboardWarningDto { Count = deadlines.WarningCount, MinDaysLeft = deadlines.MinDaysLeft },
                    ReturnedHeld = overview.Groups.ReturnedHeld,
                },
            };
        }

        // Trang chủ Nhập liệu: văn bản mình đang giữ Data ở mọi cặp, sản lượng được tính cho mình, tiền của mình kể cả dự án Hết hạn / đã gỡ
        public async Task<ViewDataDashboardDto> FindData(FindDashboardDto dto)
        {
            _logger.LogInformation($"{nameof(FindData)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            DashboardDomainService.EnsureRole(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId), RoleConstants.ROLE_DATA);
            var today = GetVietnamTime().Date;
            // Dự án Lưu trữ chỉ Admin thấy: chỉ tính các cặp của mình ở dự án không Lưu trữ
            var staffPairs = await _dashboardQuery.FindStaffPairs(currentUserId);
            var (fromDate, toDate) = SubmissionDomainService.NormalizeStatsDateRange(dto.FromDate, dto.ToDate, today);
            var (previousFromDate, previousToDate) = DashboardDomainService.ResolvePreviousRange(fromDate, toDate);

            var latest = await _submissionQuery.FindLatestWorking(staffPairs, SubmissionConst.LATEST_WORKING_TYPE_CHECK, currentUserId, currentUserId);
            var groups = DashboardDomainService.SummarizeDocuments(await _dashboardQuery.FindDocumentCounts(staffPairs, currentUserId));
            var entryCount = (await _submissionQuery.FindEntryUserCounts(staffPairs, fromDate, toDate, [currentUserId])).FirstOrDefault();
            var previousEntryCount = (await _submissionQuery.FindEntryUserCounts(staffPairs, previousFromDate, previousToDate, [currentUserId])).FirstOrDefault();
            var checkedCountByDay = await _submissionQuery.FindEntryDailyCounts(staffPairs, fromDate, toDate, currentUserId);
            var money = await SumWageAsync(await _dashboardQuery.FindProjects(null, await _dashboardQuery.FindMemberProjectIds(currentUserId, true)),
                (_, member) => member.UserId == currentUserId);
            var heldReturned = await _dashboardQuery.FindHeldReturned(currentUserId);
            var nearPool = heldReturned.Where(r => DashboardDomainService.IsOneReturnFromPool(r.ReturnCount)).ToList();
            var mostReturnedPair = heldReturned
                .GroupBy(r => new { r.ProjectId, r.DocumentTypeId })
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();
            var deadlines = await SummarizeDeadlinesAsync((await _dashboardQuery.FindMemberProjectIds(currentUserId, false)).ToHashSet(), today);

            return new ViewDataDashboardDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                Latest = ToLatestDto(latest),
                ToCheck = new ViewDashboardToCheckDto { Total = groups.NotChecked + groups.Returned, Returned = groups.Returned },
                Checked = new ViewDashboardCheckedDto
                {
                    Total = entryCount?.DocumentCount ?? 0,
                    DeltaPercent = DashboardDomainService.CalculateDeltaPercent(entryCount?.DocumentCount ?? 0, previousEntryCount?.DocumentCount ?? 0),
                    WorkingDays = entryCount?.WorkingDays ?? 0,
                    Days = EachDay(fromDate, toDate)
                        .Select(day => new GetListDashboardCheckedDayDto { Date = day, CheckedCount = checkedCountByDay.GetValueOrDefault(day) })
                        .ToList(),
                },
                Money = new ViewDashboardStaffMoneyDto { ActualAmount = money.ActualAmount, Quantity = money.Quantity },
                Documents = ToDocumentsDto(groups),
                TopWrongFields = await _submissionQuery.FindTopWrongFields(staffPairs, fromDate, toDate, currentUserId, null, DashboardConst.TOP_LIMIT),
                Alerts = new ViewDataDashboardAlertsDto
                {
                    ReturnedTwice = new ViewDashboardReturnedTwiceDto
                    {
                        Count = nearPool.Count,
                        First = nearPool.Select(r => new ViewDashboardSubmissionRefDto { ProjectId = r.ProjectId, DocumentTypeId = r.DocumentTypeId, SubmissionId = r.SubmissionId })
                            .FirstOrDefault(),
                    },
                    Returned = new ViewDashboardPairCountDto
                    {
                        Count = heldReturned.Count,
                        ProjectId = mostReturnedPair?.Key.ProjectId,
                        DocumentTypeId = mostReturnedPair?.Key.DocumentTypeId,
                    },
                    WarningProjects = new ViewDashboardWarningDto { Count = deadlines.WarningCount, MinDaysLeft = deadlines.MinDaysLeft },
                },
            };
        }

        // Trang chủ QA: văn bản chờ mình chấm, lượt chấm được tính cho mình, tiền của mình kể cả dự án Hết hạn / đã gỡ
        public async Task<ViewQaDashboardDto> FindQa(FindDashboardDto dto)
        {
            _logger.LogInformation($"{nameof(FindQa)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            DashboardDomainService.EnsureRole(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId), RoleConstants.ROLE_QA);
            var today = GetVietnamTime().Date;
            // Dự án Lưu trữ chỉ Admin thấy: chỉ tính các cặp của mình ở dự án không Lưu trữ
            var staffPairs = await _dashboardQuery.FindStaffPairs(currentUserId);
            var (fromDate, toDate) = SubmissionDomainService.NormalizeStatsDateRange(dto.FromDate, dto.ToDate, today);
            var (previousFromDate, previousToDate) = DashboardDomainService.ResolvePreviousRange(fromDate, toDate);

            var latest = await _submissionQuery.FindLatestWorking(staffPairs, SubmissionConst.LATEST_WORKING_TYPE_QA, currentUserId, currentUserId);
            var waitingRows = await _dashboardQuery.FindQaWaiting(currentUserId);
            var mostWaitingPair = waitingRows.OrderByDescending(w => w.Count).FirstOrDefault();
            var reviewDays = (await _submissionQuery.FindReviewerDailyCounts(staffPairs, fromDate, toDate, currentUserId)).ToDictionary(d => d.Date);
            var previousReviewTotal = (await _submissionQuery.FindReviewerDailyCounts(staffPairs, previousFromDate, previousToDate, currentUserId))
                .Sum(d => d.PassedCount + d.FailedCount);
            var passed = reviewDays.Values.Sum(d => d.PassedCount);
            var failed = reviewDays.Values.Sum(d => d.FailedCount);
            var money = await SumWageAsync(await _dashboardQuery.FindProjects(null, await _dashboardQuery.FindMemberProjectIds(currentUserId, true)),
                (_, member) => member.UserId == currentUserId);
            var deadlines = await SummarizeDeadlinesAsync((await _dashboardQuery.FindMemberProjectIds(currentUserId, false)).ToHashSet(), today);

            return new ViewQaDashboardDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                Latest = ToLatestDto(latest),
                Waiting = new ViewDashboardWaitingDto { Total = waitingRows.Sum(w => w.Count), Rechecked = waitingRows.Sum(w => w.RecheckedCount) },
                Reviews = new ViewDashboardReviewsDto
                {
                    Total = passed + failed,
                    Passed = passed,
                    Failed = failed,
                    PassRate = DashboardDomainService.ToRate(passed, passed + failed),
                    DeltaPercent = DashboardDomainService.CalculateDeltaPercent(passed + failed, previousReviewTotal),
                    Days = EachDay(fromDate, toDate)
                        .Select(day => new GetListDashboardReviewDayDto
                        {
                            Date = day,
                            PassedCount = reviewDays.GetValueOrDefault(day)?.PassedCount ?? 0,
                            FailedCount = reviewDays.GetValueOrDefault(day)?.FailedCount ?? 0,
                        })
                        .ToList(),
                },
                Money = new ViewDashboardStaffMoneyDto { ActualAmount = money.ActualAmount, Quantity = money.Quantity },
                TopWrongFields = await _submissionQuery.FindTopWrongFields(staffPairs, fromDate, toDate, null, currentUserId, DashboardConst.TOP_LIMIT),
                Alerts = new ViewQaDashboardAlertsDto
                {
                    Rechecked = waitingRows.Sum(w => w.RecheckedCount),
                    Waiting = new ViewDashboardWaitingAlertDto
                    {
                        Count = waitingRows.Sum(w => w.Count),
                        OldestBatchDate = await _dashboardQuery.FindOldestOpenQaBatchDate(currentUserId),
                        ProjectId = mostWaitingPair?.ProjectId,
                        DocumentTypeId = mostWaitingPair?.DocumentTypeId,
                    },
                    WarningProjects = new ViewDashboardWarningDto { Count = deadlines.WarningCount, MinDaysLeft = deadlines.MinDaysLeft },
                },
            };
        }

        // Phần chung Admin / Leader trên cùng phạm vi cặp: nhóm trạng thái, tiến độ, sản lượng theo ngày (luật progress-stats/daily), QA đạt lần đầu
        // (luật qa-stats/summary, chỉ cặp dự án có QA) kèm chênh lệch điểm với kỳ trước; luỹ kế chỉ Admin cần
        private async Task<DashboardOverview> BuildOverviewAsync(List<SubmissionPairDto>? pairs, List<SubmissionPairDto> qaPairs, DateTime fromDate, DateTime toDate,
            bool includeCumulative)
        {
            var (previousFromDate, previousToDate) = DashboardDomainService.ResolvePreviousRange(fromDate, toDate);
            var periodDays = (toDate - fromDate).Days + 1;

            var groups = DashboardDomainService.SummarizeDocuments(await _dashboardQuery.FindDocumentCounts(pairs, null));
            var daily = (await _submissionQuery.FindProgressDailyStats(pairs, fromDate, toDate, null)).Days.ToDictionary(d => d.Date);
            var firstReviews = (await _submissionQuery.FindFirstReviewDailyCounts(qaPairs, fromDate, toDate)).ToDictionary(d => d.Date);
            var previousFirstReviews = await _submissionQuery.FindFirstReviewDailyCounts(qaPairs, previousFromDate, previousToDate);
            var lastChecked = await _dashboardQuery.FindLastCheckedDays(pairs);
            var lastCheckedByDay = lastChecked.Where(d => d.Date.HasValue).ToDictionary(d => d.Date!.Value, d => d.Count);
            var checkedInPeriod = lastCheckedByDay.Where(d => d.Key >= fromDate && d.Key <= toDate).Sum(d => d.Value);

            List<int>? cumulativeChecked = null;
            List<int>? cumulativeQaPassed = null;
            if (includeCumulative)
            {
                var lastQaPassed = await _dashboardQuery.FindLastQaPassedDays(pairs);
                cumulativeChecked = DashboardDomainService.Accumulate(lastCheckedByDay, lastChecked.Where(d => !d.Date.HasValue).Sum(d => d.Count), fromDate, toDate);
                cumulativeQaPassed = DashboardDomainService.Accumulate(lastQaPassed.Where(d => d.Date.HasValue).ToDictionary(d => d.Date!.Value, d => d.Count),
                    lastQaPassed.Where(d => !d.Date.HasValue).Sum(d => d.Count), fromDate, toDate);
            }

            var firstReviewCount = firstReviews.Values.Sum(d => d.FirstReviewCount);
            var firstPassCount = firstReviews.Values.Sum(d => d.FirstPassCount);
            var firstPassRate = DashboardDomainService.ToRate(firstPassCount, firstReviewCount);
            var previousFirstPassRate = DashboardDomainService.ToRate(previousFirstReviews.Sum(d => d.FirstPassCount), previousFirstReviews.Sum(d => d.FirstReviewCount));

            return new DashboardOverview(
                groups,
                new ViewDashboardProgressDto
                {
                    Percent = DashboardDomainService.ToPercent(groups.Checked, groups.Total),
                    DeltaPoints = DashboardDomainService.ToPercent(checkedInPeriod, groups.Total),
                    CheckedInPeriod = checkedInPeriod,
                    AveragePerDay = DashboardDomainService.CalculateAveragePerDay(checkedInPeriod, periodDays),
                    EtaDays = DashboardDomainService.CalculateEtaDays(groups.Total, groups.Checked, checkedInPeriod, periodDays),
                },
                EachDay(fromDate, toDate)
                    .Select((day, index) => new GetListDashboardDayDto
                    {
                        Date = day,
                        CheckedCount = daily.GetValueOrDefault(day)?.CheckedCount ?? 0,
                        QaPassedCount = daily.GetValueOrDefault(day)?.QaPassedCount ?? 0,
                        FirstReviewCount = firstReviews.GetValueOrDefault(day)?.FirstReviewCount ?? 0,
                        FirstPassCount = firstReviews.GetValueOrDefault(day)?.FirstPassCount ?? 0,
                        CumulativeChecked = cumulativeChecked?[index],
                        CumulativeQaPassed = cumulativeQaPassed?[index],
                    })
                    .ToList(),
                new ViewDashboardFirstPassDto
                {
                    FirstReviewCount = firstReviewCount,
                    FirstPassCount = firstPassCount,
                    Rate = firstPassRate,
                    DeltaPoints = DashboardDomainService.CalculateDeltaPoints(firstPassRate, previousFirstPassRate),
                });
        }

        // Cộng thành tiền các dòng Data / QA được chọn theo đúng luật tiền công (khối lượng đọc từ cache tiền công từng dự án); thành viên đã gỡ
        // không còn khối lượng thì bỏ như màn Tiền công
        private async Task<WageTotal> SumWageAsync(List<DashboardProjectDto> projects, Func<int, WageMemberDto, bool> isIncluded)
        {
            var actualAmount = 0m;
            var companyAmount = 0m;
            var hasCompanyPrice = false;
            var quantity = 0;
            HashSet<string> userIds = [];
            foreach (var project in projects)
            {
                var members = await _wageQuery.FindMembers(project.Id);
                var quantities = await _wageQuery.FindQuantities(project.Id);
                foreach (var member in members.Where(m => m.Role != RoleConstants.ROLE_LEADER && isIncluded(project.Id, m)))
                {
                    var memberQuantity = quantities.GetValueOrDefault((member.DocumentTypeId, member.UserId)) ?? new WageQuantityDto();
                    var line = WageDomainService.CalculateLine(member.Role, project.IsQaEnabled, memberQuantity.FieldCount, memberQuantity.ReviewCount,
                        member.ActualPrice, member.CompanyPrice, true);
                    if (member.IsRemoved && line.Quantity == 0)
                    {
                        continue;
                    }
                    actualAmount += line.ActualAmount;
                    companyAmount += line.CompanyAmount ?? 0m;
                    hasCompanyPrice |= member.CompanyPrice.HasValue;
                    quantity += line.Quantity;
                    userIds.Add(member.UserId);
                }
            }
            return new WageTotal(actualAmount, hasCompanyPrice ? companyAmount : null, quantity, userIds.Count);
        }

        // Hạn dự án theo số ngày báo trước đang cấu hình; projectIds null = mọi dự án
        private async Task<DashboardDeadlineSummary> SummarizeDeadlinesAsync(HashSet<int>? projectIds, DateTime today)
        {
            var settings = await _projectConfigDomainService.GetDeadlineSettingsAsync();
            var projects = (await _projectRepository.GetWithEndedAtByStatusesAsync(ProjectConst.DEADLINE_STATUSES))
                .Where(p => projectIds == null || projectIds.Contains(p.Id))
                .ToList();
            return DashboardDomainService.SummarizeDeadlines(projects, today, settings.WarningDays);
        }

        // Nhóm trạng thái ra response (bỏ số chưa giao chỉ dùng nội bộ)
        private static ViewDashboardDocumentsDto ToDocumentsDto(DashboardDocumentGroups groups)
        {
            return new ViewDashboardDocumentsDto
            {
                Total = groups.Total,
                Checked = groups.Checked,
                NotChecked = groups.NotChecked,
                Returned = groups.Returned,
                ReturnedHeld = groups.ReturnedHeld,
                ReturnedPool = groups.ReturnedPool,
                QaPassed = groups.QaPassed,
                WaitingQa = groups.WaitingQa,
                CheckedNoQa = groups.CheckedNoQa,
            };
        }

        // Văn bản đang làm gần nhất ra khối "Tiếp tục" của trang chủ
        private static ViewDashboardLatestDto? ToLatestDto(ViewLatestWorkingSubmissionDto? latest)
        {
            return latest == null ? null : new ViewDashboardLatestDto
            {
                SubmissionId = latest.SubmissionId,
                ProjectId = latest.ProjectId,
                DocumentTypeId = latest.DocumentTypeId,
                FileName = latest.FileName,
                Box = latest.Box,
                ProfileRange = latest.ProfileRange,
                WorkedDate = latest.WorkedDate,
            };
        }

        // Đủ mọi ngày của kỳ để FE vẽ thẳng, ngày trống có số 0
        private static IEnumerable<DateTime> EachDay(DateTime fromDate, DateTime toDate)
        {
            for (var day = fromDate.Date; day <= toDate.Date; day = day.AddDays(1))
            {
                yield return day;
            }
        }
    }
}
