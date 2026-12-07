using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Ai.Dtos.ProjectAiConfig;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Ai.Models.Repositories;
using sh.be.domain.Module.Ai.ProjectConfigs.Entities;
using sh.be.domain.Module.Ai.ProjectConfigs.Repositories;
using sh.be.domain.Module.Ai.ProjectConfigs.Services;
using sh.be.domain.Module.Ai.Prompts.Repositories;
using sh.be.domain.Module.Ai.Providers.Repositories;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Ai.Implements
{
    public class ProjectAiConfigService : BaseService, IProjectAiConfigService
    {
        private readonly IProjectAiConfigRepository _projectAiConfigRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IAiModelRepository _aiModelRepository;
        private readonly IAiProviderRepository _aiProviderRepository;
        private readonly IPromptTemplateRepository _promptTemplateRepository;

        public ProjectAiConfigService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<ProjectAiConfigService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IProjectAiConfigRepository projectAiConfigRepository, IProjectRepository projectRepository, IAiModelRepository aiModelRepository, IAiProviderRepository aiProviderRepository,
            IPromptTemplateRepository promptTemplateRepository
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _projectAiConfigRepository = projectAiConfigRepository;
            _projectRepository = projectRepository;
            _aiModelRepository = aiModelRepository;
            _aiProviderRepository = aiProviderRepository;
            _promptTemplateRepository = promptTemplateRepository;
        }

        // Cấu hình AI của cặp dự án · loại văn bản, chưa cấu hình thì trả null
        public async Task<ViewProjectAiConfigDto?> FindByPair(int projectId, int documentTypeId)
        {
            _logger.LogInformation($"{nameof(FindByPair)}, projectId={projectId}, documentTypeId={documentTypeId}");
            await EnsurePairAsync(projectId, documentTypeId);
            var config = await _projectAiConfigRepository.FindByProjectAndDocumentTypeAsync(projectId, documentTypeId);
            return config == null ? null : new ViewProjectAiConfigDto
            {
                Id = config.Id,
                ProjectId = config.ProjectId,
                DocumentTypeId = config.DocumentTypeId,
                AiMode = config.AiMode,
                PrimaryModelId = config.PrimaryModelId,
                FallbackModelId = config.FallbackModelId,
                PromptTemplateId = config.PromptTemplateId,
                ParamsOverrideJson = config.ParamsOverrideJson,
                ExtraInstruction = config.ExtraInstruction,
                PageRuleJson = config.PageRuleJson,
                ParallelLimit = config.ParallelLimit,
                CreatedDate = config.CreatedDate,
                ModifiedDate = config.ModifiedDate,
            };
        }

        // Tạo hoặc sửa cấu hình của cặp; model chính / dự phòng phải gọi được theo chế độ AI, prompt ghim phải là bản đã xuất bản của đúng loại văn bản
        public async Task<int> Save(int projectId, int documentTypeId, SaveProjectAiConfigDto dto)
        {
            _logger.LogInformation($"{nameof(Save)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsurePairAsync(projectId, documentTypeId);
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var parallelLimit = dto.ParallelLimit ?? ProjectAiConfigConst.PARALLEL_LIMIT_DEFAULT;
            var config = await _projectAiConfigRepository.FindByProjectAndDocumentTypeAsync(projectId, documentTypeId);
            var oldData = config == null ? null : CreateAuditSnapshot(config);
            if (config == null)
            {
                config = ProjectAiConfig.Create(projectId, documentTypeId, dto.AiMode, dto.PrimaryModelId, dto.FallbackModelId, dto.PromptTemplateId,
                    dto.ParamsOverrideJson, dto.ExtraInstruction, dto.PageRuleJson, parallelLimit, currentUserId, now);
                _projectAiConfigRepository.Add(config);
            }
            else
            {
                config.Update(dto.AiMode, dto.PrimaryModelId, dto.FallbackModelId, dto.PromptTemplateId, dto.ParamsOverrideJson, dto.ExtraInstruction,
                    dto.PageRuleJson, parallelLimit, currentUserId, now);
            }

            foreach (var modelId in new int?[] { dto.PrimaryModelId, dto.FallbackModelId }.OfType<int>())
            {
                var aiModel = await _aiModelRepository.FindByIdAsync(modelId)
                    ?? throw new UserFriendlyException(ErrorCodes.AiErrorModelNotFound);
                ProjectAiConfigDomainService.ResolveUsable(dto.AiMode, aiModel, await _aiProviderRepository.FindByIdAsync(aiModel.ProviderId));
            }
            if (dto.PromptTemplateId.HasValue)
            {
                var template = await _promptTemplateRepository.FindByIdAsync(dto.PromptTemplateId.Value);
                if (template == null || template.DocumentTypeId != documentTypeId || template.Status != PromptTemplateConst.STATUS_PUBLISHED)
                {
                    throw new UserFriendlyException(ErrorCodes.AiErrorPromptTemplateNotFound);
                }
            }

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _unitOfWork.SaveChangesAsync();

                AddAuditLog(AuditLogConstants.ACTION_PROJECT_AI_CONFIG_SAVE,
                    oldData == null ? AuditLogConstants.ACTION_TYPE_CREATE : AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Lưu cấu hình AI của dự án Id = {projectId}, loại văn bản Id = {documentTypeId}", oldData, CreateAuditSnapshot(config));
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Save)}, projectId={projectId}, documentTypeId={documentTypeId}");
                await transaction.RollbackAsync();
                throw;
            }
            return config.Id;
        }

        // Xoá mềm cấu hình của cặp để model / nhà cung cấp đang bị giữ có thể tắt được
        public async Task Delete(int projectId, int documentTypeId)
        {
            _logger.LogInformation($"{nameof(Delete)}, projectId={projectId}, documentTypeId={documentTypeId}");
            await EnsurePairAsync(projectId, documentTypeId);
            var config = await _projectAiConfigRepository.FindByProjectAndDocumentTypeAsync(projectId, documentTypeId)
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorProjectConfigUnavailable);
            var oldData = CreateAuditSnapshot(config);

            config.Delete(getCurrentUserId(), GetVietnamTime());

            AddAuditLog(AuditLogConstants.ACTION_PROJECT_AI_CONFIG_DELETE, AuditLogConstants.ACTION_TYPE_DELETE,
                $"Xóa cấu hình AI của dự án Id = {projectId}, loại văn bản Id = {documentTypeId}", oldData, null);
            await _unitOfWork.SaveChangesAsync();
        }

        private async Task EnsurePairAsync(int projectId, int documentTypeId)
        {
            if (!await _projectRepository.ExistsActiveDocumentTypeAsync(projectId, documentTypeId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeNotInProject);
            }
        }

        private static object CreateAuditSnapshot(ProjectAiConfig config)
        {
            return new
            {
                config.Id,
                config.ProjectId,
                config.DocumentTypeId,
                config.AiMode,
                config.PrimaryModelId,
                config.FallbackModelId,
                config.PromptTemplateId,
                config.ParamsOverrideJson,
                config.ExtraInstruction,
                config.PageRuleJson,
                config.ParallelLimit,
            };
        }
    }
}
