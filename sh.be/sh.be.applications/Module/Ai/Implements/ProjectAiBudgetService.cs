using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Ai.Dtos.ProjectAiBudget;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Ai.Budgets.Entities;
using sh.be.domain.Module.Ai.Budgets.Repositories;
using sh.be.domain.Module.Ai.Budgets.Services;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Ai.Implements
{
    public class ProjectAiBudgetService : BaseService, IProjectAiBudgetService
    {
        private readonly IProjectAiBudgetRepository _projectAiBudgetRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IAiUsageQuery _aiUsageQuery;

        public ProjectAiBudgetService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<ProjectAiBudgetService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IProjectAiBudgetRepository projectAiBudgetRepository, IProjectRepository projectRepository, IAiUsageQuery aiUsageQuery
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _projectAiBudgetRepository = projectAiBudgetRepository;
            _projectRepository = projectRepository;
            _aiUsageQuery = aiUsageQuery;
        }

        // Hạn mức và số đã dùng của dự án; chưa đặt hạn mức thì TokenLimit = null
        public async Task<ViewProjectAiBudgetDto> FindByProject(int projectId)
        {
            _logger.LogInformation($"{nameof(FindByProject)}, projectId={projectId}");
            await EnsureProjectAsync(projectId);
            var budget = await _projectAiBudgetRepository.FindByProjectAsync(projectId);
            var usage = await _aiUsageQuery.FindProjectUsage(projectId);
            return new ViewProjectAiBudgetDto
            {
                ProjectId = projectId,
                TokenLimit = budget?.TokenLimit,
                UsedTokens = usage.UsedTokens,
                ReadCount = usage.ReadCount,
                FailedCount = usage.FailedCount,
                AverageTokens = usage.TokenReadCount == 0 ? 0 : usage.UsedTokens / usage.TokenReadCount,
                IsExhausted = ProjectAiBudgetDomainService.IsExhausted(budget?.TokenLimit, usage.UsedTokens),
            };
        }

        // Đặt hoặc bỏ hạn mức; số đã dùng không bị đặt lại
        public async Task Save(int projectId, SaveProjectAiBudgetDto dto)
        {
            _logger.LogInformation($"{nameof(Save)}, projectId={projectId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureProjectAsync(projectId);
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var budget = await _projectAiBudgetRepository.FindByProjectAsync(projectId);
            var oldData = budget == null ? null : new { budget.ProjectId, budget.TokenLimit };
            if (budget == null)
            {
                budget = ProjectAiBudget.Create(projectId, dto.TokenLimit, currentUserId, now);
                _projectAiBudgetRepository.Add(budget);
            }
            else
            {
                budget.Update(dto.TokenLimit, currentUserId, now);
            }

            AddAuditLog(AuditLogConstants.ACTION_PROJECT_AI_BUDGET_SAVE,
                oldData == null ? AuditLogConstants.ACTION_TYPE_CREATE : AuditLogConstants.ACTION_TYPE_UPDATE,
                $"Đặt hạn mức token AI của dự án Id = {projectId}", oldData, new { budget.ProjectId, budget.TokenLimit });
            await _unitOfWork.SaveChangesAsync();
        }

        private async Task EnsureProjectAsync(int projectId)
        {
            if (await _projectRepository.FindByIdAsync(projectId) == null)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            }
        }
    }
}
