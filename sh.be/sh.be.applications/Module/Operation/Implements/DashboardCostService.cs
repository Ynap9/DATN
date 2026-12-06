using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Operation.Dtos.Dashboard;
using sh.be.applications.Module.Operation.Dtos.Wage;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.applications.Module.Operation.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.Dashboards.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Operation.Implements
{
    public class DashboardCostService : BaseService, IDashboardCostService
    {
        private readonly IRoleRepository _roleRepository;
        private readonly IUserRepository _userRepository;
        private readonly IDashboardCostQuery _dashboardCostQuery;
        private readonly IWageService _wageService;

        public DashboardCostService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<DashboardCostService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IRoleRepository roleRepository, IUserRepository userRepository, IDashboardCostQuery dashboardCostQuery, IWageService wageService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _roleRepository = roleRepository;
            _userRepository = userRepository;
            _dashboardCostQuery = dashboardCostQuery;
            _wageService = wageService;
        }

        private record ProjectRows(CostProjectDto Project, List<GetListWageDto> Rows);

        // Tổng chi phí mọi dự án chưa xoá: tiền của dự án được tính tiền, số văn bản / đã kiểm của mọi dự án
        public async Task<ViewCostSummaryDto> FindSummary()
        {
            _logger.LogInformation($"{nameof(FindSummary)}");
            var currentUserId = await EnsureAdminAsync();
            var projects = await _dashboardCostQuery.FindProjects(null, null, ProjectConst.STATUSES.ToList());
            var projectRows = await LoadRowsAsync(projects.Where(p => DashboardDomainService.IsCostCounted(p.Status)).ToList(), currentUserId);
            var total = DashboardDomainService.SumCost(projectRows.SelectMany(pr => pr.Rows.Select(r => ToCostLine(pr.Project.Status, r))).ToList());

            return new ViewCostSummaryDto
            {
                ActualAmount = total.ActualAmount,
                CompanyAmount = total.CompanyAmount,
                Difference = total.Difference,
                TotalDocuments = projects.Sum(p => p.TotalDocuments),
                CheckedDocuments = projects.Sum(p => p.CheckedDocuments),
            };
        }

        // Chi phí theo dự án: lọc tên / giai đoạn, sắp hạn kết thúc sớm nhất trước (không có hạn xuống cuối), tổng tiền của toàn bộ kết quả lọc
        public async Task<ViewCostProjectPagingDto> FindProjects(FindCostProjectsDto dto)
        {
            _logger.LogInformation($"{nameof(FindProjects)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = await EnsureAdminAsync();
            DashboardDomainService.EnsureCostPageSize(dto.PageSize);
            var statuses = DashboardDomainService.ResolveCostStatuses(dto.Statuses);
            var projectRows = await LoadRowsAsync(await _dashboardCostQuery.FindProjects(null, dto.Keyword, statuses), currentUserId);

            var items = projectRows
                .OrderBy(pr => pr.Project.EndedAt == null)
                .ThenBy(pr => pr.Project.EndedAt)
                .ThenBy(pr => pr.Project.Name)
                .Select(pr =>
                {
                    var isCounted = DashboardDomainService.IsCostCounted(pr.Project.Status);
                    var total = DashboardDomainService.SumCost(pr.Rows.Select(r => ToCostLine(pr.Project.Status, r)).ToList());
                    return new GetListCostProjectDto
                    {
                        ProjectId = pr.Project.Id,
                        Name = pr.Project.Name,
                        Status = pr.Project.Status,
                        IsQaEnabled = pr.Project.IsQaEnabled,
                        DataMembers = pr.Rows.Where(r => r.Role == RoleConstants.ROLE_DATA && r.IsActive && !r.IsRemoved).Select(r => r.UserId).Distinct().Count(),
                        QaMembers = pr.Rows.Where(r => r.Role == RoleConstants.ROLE_QA && r.IsActive && !r.IsRemoved).Select(r => r.UserId).Distinct().Count(),
                        TotalDocuments = pr.Project.TotalDocuments,
                        CheckedDocuments = pr.Project.CheckedDocuments,
                        CheckedPercent = DashboardDomainService.ToPercent(pr.Project.CheckedDocuments, pr.Project.TotalDocuments),
                        QaPassedDocuments = pr.Project.IsQaEnabled ? pr.Project.QaPassedDocuments : null,
                        ActualAmount = isCounted ? total.ActualAmount : null,
                        CompanyAmount = isCounted ? total.CompanyAmount : null,
                        Difference = isCounted ? total.Difference : null,
                    };
                })
                .ToList();
            var summary = DashboardDomainService.SumCost(projectRows.SelectMany(pr => pr.Rows.Select(r => ToCostLine(pr.Project.Status, r))).ToList());
            var qaProjects = projectRows.Where(pr => pr.Project.IsQaEnabled).ToList();

            return new ViewCostProjectPagingDto
            {
                Items = items.Skip(dto.GetSkip()).Take(dto.PageSize).ToList(),
                TotalItems = items.Count,
                Summary = new ViewCostProjectSummaryDto
                {
                    ActualAmount = summary.ActualAmount,
                    CompanyAmount = summary.CompanyAmount,
                    Difference = summary.Difference,
                    TotalDocuments = projectRows.Sum(pr => pr.Project.TotalDocuments),
                    QaPassedDocuments = qaProjects.Count > 0 ? qaProjects.Sum(pr => pr.Project.QaPassedDocuments) : null,
                },
            };
        }

        // Chi tiết chi phí một dự án: các dòng tiền công (như màn Tiền công của Admin) + văn bản Đã kiểm không ai giữ Data theo loại văn bản
        public async Task<ViewCostProjectDto> FindProject(int projectId)
        {
            _logger.LogInformation($"{nameof(FindProject)}, projectId={projectId}");
            var currentUserId = await EnsureAdminAsync();
            var project = (await _dashboardCostQuery.FindProjects(projectId, null, ProjectConst.STATUSES.ToList())).FirstOrDefault()
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var rows = await _wageService.FindRows(project.Id, project.IsQaEnabled, currentUserId, true);
            var isCounted = DashboardDomainService.IsCostCounted(project.Status);

            var items = rows
                .OrderBy(r => r.DocumentTypeId)
                .ThenBy(r => r.Role)
                .ThenBy(r => r.FullName)
                .Select(r => new GetListCostProjectRowDto
                {
                    DocumentTypeId = r.DocumentTypeId,
                    DocumentTypeName = r.DocumentTypeName,
                    UserId = r.UserId,
                    UserName = r.UserName,
                    FullName = r.FullName,
                    Role = r.Role,
                    IsRemoved = r.IsRemoved,
                    DocumentCount = r.Role == RoleConstants.ROLE_QA ? r.ReviewDocumentCount : r.DocumentCount,
                    Quantity = r.Quantity,
                    ActualAmount = isCounted ? r.ActualAmount : null,
                    CompanyAmount = isCounted ? r.CompanyAmount : null,
                })
                .ToList();
            items.AddRange((await _dashboardCostQuery.FindUnassigned(project.Id))
                .Where(u => u.DocumentCount > 0)
                .Select(u => new GetListCostProjectRowDto
                {
                    DocumentTypeId = u.DocumentTypeId,
                    DocumentTypeName = u.DocumentTypeName,
                    DocumentCount = u.DocumentCount,
                    Quantity = u.FieldCount,
                }));
            var total = DashboardDomainService.SumCost(rows.Select(r => ToCostLine(project.Status, r)).ToList());

            return new ViewCostProjectDto
            {
                ProjectId = project.Id,
                Name = project.Name,
                Status = project.Status,
                IsQaEnabled = project.IsQaEnabled,
                Items = items,
                Summary = isCounted
                    ? new ViewCostTotalDto { ActualAmount = total.ActualAmount, CompanyAmount = total.CompanyAmount, Difference = total.Difference }
                    : new ViewCostTotalDto(),
            };
        }

        // Chi phí theo người: mỗi (người, vai trò) có dòng tiền công một dòng; lọc dự án thì mọi số chỉ tính trong dự án đó
        public async Task<ViewCostUserPagingDto> FindUsers(FindCostUsersDto dto)
        {
            _logger.LogInformation($"{nameof(FindUsers)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = await EnsureAdminAsync();
            DashboardDomainService.EnsureCostPageSize(dto.PageSize);
            DashboardDomainService.EnsureCostRole(dto.Role, false);
            var projects = await _dashboardCostQuery.FindProjects(dto.ProjectId, null, ProjectConst.STATUSES.ToList());
            if (dto.ProjectId.HasValue && projects.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            }
            var projectRows = await LoadRowsAsync(projects, currentUserId);
            var heldByUserRole = (await _dashboardCostQuery.FindHeld(dto.ProjectId, null))
                .GroupBy(h => (h.UserId, h.Role))
                .ToDictionary(g => g.Key, g => (Held: g.Sum(h => h.HeldDocuments), NotDone: g.Sum(h => h.NotDoneDocuments)));

            var items = projectRows
                .SelectMany(pr => pr.Rows.Select(r => (pr.Project, Row: r)))
                .Where(x => dto.Role == null || x.Row.Role == dto.Role)
                .GroupBy(x => (x.Row.UserId, x.Row.Role))
                .Select(g =>
                {
                    var first = g.First().Row;
                    var total = DashboardDomainService.SumCost(g.Select(x => ToCostLine(x.Project.Status, x.Row)).ToList());
                    var held = heldByUserRole.GetValueOrDefault(g.Key);
                    return new GetListCostUserDto
                    {
                        UserId = first.UserId,
                        UserName = first.UserName,
                        FullName = first.FullName,
                        Role = first.Role,
                        ProjectCount = g.Where(x => !x.Row.IsRemoved).Select(x => x.Project.Id).Distinct().Count(),
                        HeldDocuments = held.Held,
                        DoneCount = g.Sum(x => x.Row.Role == RoleConstants.ROLE_QA ? x.Row.ReviewDocumentCount : x.Row.DocumentCount),
                        NotDoneDocuments = held.NotDone,
                        ActualAmount = total.ActualAmount,
                        CompanyAmount = total.CompanyAmount,
                        Difference = total.Difference,
                    };
                })
                .Where(u => string.IsNullOrEmpty(dto.Keyword) || u.UserName.Contains(dto.Keyword, StringComparison.OrdinalIgnoreCase)
                    || (u.FullName ?? "").Contains(dto.Keyword, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(u => u.ActualAmount)
                .ThenBy(u => u.UserName)
                .ToList();
            var companyItems = items.Where(u => u.CompanyAmount.HasValue).ToList();
            decimal? companyAmount = companyItems.Count > 0 ? companyItems.Sum(u => u.CompanyAmount!.Value) : null;
            var actualAmount = items.Sum(u => u.ActualAmount);

            return new ViewCostUserPagingDto
            {
                Items = items.Skip(dto.GetSkip()).Take(dto.PageSize).ToList(),
                TotalItems = items.Count,
                Summary = new ViewCostMoneyDto
                {
                    ActualAmount = actualAmount,
                    CompanyAmount = companyAmount,
                    Difference = companyAmount.HasValue ? companyItems.Sum(u => u.Difference!.Value) : null,
                },
            };
        }

        // Chi tiết chi phí một người ở một vai trò: mỗi (dự án, loại văn bản) có dòng tiền công một dòng; dự án Hết hạn không có tiền
        public async Task<ViewCostUserDto> FindUser(string userId, FindCostUserDto dto)
        {
            _logger.LogInformation($"{nameof(FindUser)}, userId={userId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = await EnsureAdminAsync();
            DashboardDomainService.EnsureCostRole(dto.Role, true);
            var user = await _userRepository.FindByIdAsync(userId)
                ?? throw new UserFriendlyException(ErrorCodes.AuthErrorUserNotFound);
            var projectRows = await LoadRowsAsync(await _dashboardCostQuery.FindProjects(null, null, ProjectConst.STATUSES.ToList()), currentUserId);
            var heldByPair = (await _dashboardCostQuery.FindHeld(null, userId))
                .Where(h => h.Role == dto.Role)
                .ToDictionary(h => (h.ProjectId, h.DocumentTypeId), h => h.HeldDocuments);

            var lines = projectRows
                .SelectMany(pr => pr.Rows.Where(r => r.UserId == userId && r.Role == dto.Role).Select(r => (pr.Project, Row: r)))
                .OrderBy(x => x.Project.Name)
                .ThenBy(x => x.Row.DocumentTypeName)
                .ToList();
            var items = lines
                .Select(x =>
                {
                    var isCounted = DashboardDomainService.IsCostCounted(x.Project.Status);
                    return new GetListCostUserProjectDto
                    {
                        ProjectId = x.Project.Id,
                        ProjectName = x.Project.Name,
                        Status = x.Project.Status,
                        DocumentTypeId = x.Row.DocumentTypeId,
                        DocumentTypeName = x.Row.DocumentTypeName,
                        HeldDocuments = heldByPair.GetValueOrDefault((x.Project.Id, x.Row.DocumentTypeId)),
                        DoneCount = x.Row.Role == RoleConstants.ROLE_QA ? x.Row.ReviewDocumentCount : x.Row.DocumentCount,
                        Quantity = x.Row.Quantity,
                        ActualAmount = isCounted ? x.Row.ActualAmount : null,
                        CompanyAmount = isCounted ? x.Row.CompanyAmount : null,
                    };
                })
                .ToList();
            var total = DashboardDomainService.SumCost(lines.Select(x => ToCostLine(x.Project.Status, x.Row)).ToList());

            return new ViewCostUserDto
            {
                UserId = user.Id,
                UserName = user.UserName ?? String.Empty,
                FullName = user.FullName,
                Role = dto.Role!,
                Items = items,
                Summary = new ViewCostUserTotalDto
                {
                    HeldDocuments = items.Sum(i => i.HeldDocuments),
                    DoneCount = items.Sum(i => i.DoneCount),
                    Quantity = items.Sum(i => i.Quantity),
                    ActualAmount = total.ActualAmount,
                    CompanyAmount = total.CompanyAmount,
                    Difference = total.Difference,
                },
            };
        }

        // Màn Chi phí chỉ cho Admin / SuperAdmin như trang chủ Admin; trả id người gọi
        private async Task<string> EnsureAdminAsync()
        {
            var currentUserId = getCurrentUserId();
            DashboardDomainService.EnsureRole(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId), RoleConstants.ROLE_ADMIN);
            return currentUserId;
        }

        // Dòng tiền công của từng dự án theo phạm vi Admin (khối lượng đọc từ cache tiền công 60 giây)
        private async Task<List<ProjectRows>> LoadRowsAsync(List<CostProjectDto> projects, string currentUserId)
        {
            List<ProjectRows> result = [];
            foreach (var project in projects)
            {
                result.Add(new ProjectRows(project, await _wageService.FindRows(project.Id, project.IsQaEnabled, currentUserId, true)));
            }
            return result;
        }

        // Dòng không có giá công ty thì không góp vào giá công ty (khác 0): tổng giá công ty null khi không dòng nào có giá
        private static CostLine ToCostLine(int projectStatus, GetListWageDto row)
        {
            return new CostLine(projectStatus, row.ActualAmount, row.CompanyPrice.HasValue ? row.CompanyAmount : null);
        }
    }
}
