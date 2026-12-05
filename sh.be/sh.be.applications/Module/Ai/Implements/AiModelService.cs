using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Ai.Dtos.AiModel;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Ai.Models.Entities;
using sh.be.domain.Module.Ai.Models.Repositories;
using sh.be.domain.Module.Ai.Models.Services;
using sh.be.domain.Module.Ai.Providers.Repositories;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Ai.Implements
{
    public class AiModelService : BaseService, IAiModelService
    {
        private readonly IAiModelRepository _aiModelRepository;
        private readonly IAiProviderRepository _aiProviderRepository;
        private readonly IAiModelQuery _aiModelQuery;
        private readonly AiModelDomainService _aiModelDomainService;

        public AiModelService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<AiModelService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IAiModelRepository aiModelRepository, IAiProviderRepository aiProviderRepository, IAiModelQuery aiModelQuery, AiModelDomainService aiModelDomainService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _aiModelRepository = aiModelRepository;
            _aiProviderRepository = aiProviderRepository;
            _aiModelQuery = aiModelQuery;
            _aiModelDomainService = aiModelDomainService;
        }

        // Danh sách model, lọc theo nhà cung cấp, từ khoá, trạng thái, khả năng
        public async Task<BaseResponsePagingDto<GetListAiModelDto>> FindPaging(FindPagingAiModelDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > AiModelConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {AiModelConst.MAX_PAGE_SIZE}");
            }
            if (dto.Capability != null && !AiModelConst.CAPABILITIES.Contains(dto.Capability))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Khả năng chỉ nhận {String.Join(", ", AiModelConst.CAPABILITIES)}");
            }
            return await _aiModelQuery.FindPaging(dto);
        }

        // Chi tiết một model chưa xoá
        public async Task<FindAiModelByIdDto> FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)}, id={id}");
            return await _aiModelQuery.FindById(id)
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorModelNotFound);
        }

        // Tạo model cho một nhà cung cấp chưa xoá (đang tắt vẫn được), luật mẫu request theo giao thức của nhà cung cấp
        public async Task<int> Create(CreateAiModelDto dto)
        {
            _logger.LogInformation($"{nameof(Create)}, dto={JsonSerializer.Serialize(dto)}");
            var aiProvider = await _aiProviderRepository.FindByIdAsync(dto.ProviderId)
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorProviderNotFound);
            var aiModel = AiModel.Create(aiProvider.Id, aiProvider.Protocol, dto.Code, dto.DisplayName, dto.RemoteModelName, dto.Capabilities, dto.MaxOutputTokens,
                dto.DefaultParamsJson, dto.RequestTemplateJson, dto.ResponseMappingJson, dto.IsActive, getCurrentUserId(), GetVietnamTime());
            await _aiModelDomainService.EnsureUniqueCodeAsync(aiModel.Code);

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                _aiModelRepository.Add(aiModel);
                await _unitOfWork.SaveChangesAsync();

                AddAuditLog(AuditLogConstants.ACTION_AI_MODEL_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo model AI {aiModel.Code} của nhà cung cấp {aiProvider.Code}",
                    null, CreateAuditSnapshot(aiModel));
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Create)}, code={aiModel.Code}");
                await transaction.RollbackAsync();
                throw;
            }
            return aiModel.Id;
        }

        // Sửa model, không đổi nhà cung cấp và mã; tắt model đang được dự án dùng bị chặn
        public async Task Update(int id, UpdateAiModelDto dto)
        {
            _logger.LogInformation($"{nameof(Update)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            var aiModel = await _aiModelRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorModelNotFound);
            var aiProvider = await _aiProviderRepository.FindByIdAsync(aiModel.ProviderId)
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorProviderNotFound);
            var oldData = CreateAuditSnapshot(aiModel);

            await _aiModelDomainService.EnsureCanDeactivateAsync(aiModel, dto.IsActive);
            aiModel.Update(aiProvider.Protocol, dto.DisplayName, dto.RemoteModelName, dto.Capabilities, dto.MaxOutputTokens, dto.DefaultParamsJson,
                dto.RequestTemplateJson, dto.ResponseMappingJson, dto.IsActive, getCurrentUserId(), GetVietnamTime());

            _aiModelRepository.Update(aiModel);
            AddAuditLog(AuditLogConstants.ACTION_AI_MODEL_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật model AI {aiModel.Code}",
                oldData, CreateAuditSnapshot(aiModel));
            await _unitOfWork.SaveChangesAsync();
        }

        // Xoá mềm model; model đang được dự án dùng bị chặn
        public async Task Delete(int id)
        {
            _logger.LogInformation($"{nameof(Delete)}, id={id}");
            var aiModel = await _aiModelRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorModelNotFound);
            await _aiModelDomainService.EnsureDeletableAsync(aiModel);
            var oldData = CreateAuditSnapshot(aiModel);

            aiModel.Delete(getCurrentUserId(), GetVietnamTime());

            _aiModelRepository.Update(aiModel);
            AddAuditLog(AuditLogConstants.ACTION_AI_MODEL_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa model AI {aiModel.Code}",
                oldData, null);
            await _unitOfWork.SaveChangesAsync();
        }

        private static object CreateAuditSnapshot(AiModel aiModel)
        {
            return new
            {
                aiModel.Id,
                aiModel.ProviderId,
                aiModel.Code,
                aiModel.DisplayName,
                aiModel.RemoteModelName,
                aiModel.Capabilities,
                aiModel.MaxOutputTokens,
                aiModel.DefaultParamsJson,
                aiModel.RequestTemplateJson,
                aiModel.ResponseMappingJson,
                aiModel.IsActive,
            };
        }
    }
}
