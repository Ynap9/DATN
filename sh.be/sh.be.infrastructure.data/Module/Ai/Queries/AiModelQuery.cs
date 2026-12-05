using AutoMapper;
using Microsoft.EntityFrameworkCore;
using sh.be.applications.Module.Ai.Dtos.AiModel;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.infrastructure.data.Base;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Ai;
using sh.be.shared.HttpRequest.BaseRequest;

namespace sh.be.infrastructure.data.Module.Ai.Queries
{
    public class AiModelQuery : BaseQuery, IAiModelQuery
    {
        public AiModelQuery(ShDbContext shDbContext, IMapper mapper) : base(shDbContext, mapper)
        {
        }

        public async Task<BaseResponsePagingDto<GetListAiModelDto>> FindPaging(FindPagingAiModelDto dto)
        {
            var query = _shDbContext.AiModels.AsNoTracking();
            if (dto.ProviderId.HasValue)
            {
                query = query.Where(m => m.ProviderId == dto.ProviderId);
            }
            if (!string.IsNullOrEmpty(dto.Keyword))
            {
                query = query.Where(m => m.Code.Contains(dto.Keyword) || m.DisplayName.Contains(dto.Keyword) || m.RemoteModelName.Contains(dto.Keyword));
            }
            if (dto.IsActive.HasValue)
            {
                query = query.Where(m => m.IsActive == dto.IsActive);
            }
            if (!string.IsNullOrEmpty(dto.Capability))
            {
                query = query.Where(m => m.Capabilities.Contains(dto.Capability));
            }

            var totalCount = await query.CountAsync();

            var aiModels = await query
                .OrderByDescending(m => m.CreatedDate)
                .ThenByDescending(m => m.Id)
                .Paging(dto)
                .Select(m => new GetListAiModelDto
                {
                    Id = m.Id,
                    ProviderId = m.ProviderId,
                    ProviderName = _shDbContext.AiProviders.Where(p => p.Id == m.ProviderId).Select(p => p.Name).FirstOrDefault(),
                    ProviderProtocol = _shDbContext.AiProviders.Where(p => p.Id == m.ProviderId).Select(p => p.Protocol).FirstOrDefault(),
                    Code = m.Code,
                    DisplayName = m.DisplayName,
                    RemoteModelName = m.RemoteModelName,
                    CapabilitiesText = m.Capabilities,
                    MaxOutputTokens = m.MaxOutputTokens,
                    IsActive = m.IsActive,
                    CreatedDate = m.CreatedDate,
                })
                .ToListAsync();
            aiModels.ForEach(model => model.Capabilities = SplitCapabilities(model.CapabilitiesText));

            return new BaseResponsePagingDto<GetListAiModelDto>
            {
                Items = aiModels,
                TotalItems = totalCount,
            };
        }

        public async Task<FindAiModelByIdDto?> FindById(int id)
        {
            var aiModel = await _shDbContext.AiModels
                .AsNoTracking()
                .Where(m => m.Id == id)
                .Select(m => new FindAiModelByIdDto
                {
                    Id = m.Id,
                    ProviderId = m.ProviderId,
                    ProviderName = _shDbContext.AiProviders.Where(p => p.Id == m.ProviderId).Select(p => p.Name).FirstOrDefault(),
                    ProviderProtocol = _shDbContext.AiProviders.Where(p => p.Id == m.ProviderId).Select(p => p.Protocol).FirstOrDefault(),
                    Code = m.Code,
                    DisplayName = m.DisplayName,
                    RemoteModelName = m.RemoteModelName,
                    CapabilitiesText = m.Capabilities,
                    MaxOutputTokens = m.MaxOutputTokens,
                    DefaultParamsJson = m.DefaultParamsJson,
                    RequestTemplateJson = m.RequestTemplateJson,
                    ResponseMappingJson = m.ResponseMappingJson,
                    IsActive = m.IsActive,
                    CreatedBy = m.CreatedBy,
                    CreatedDate = m.CreatedDate,
                    ModifiedBy = m.ModifiedBy,
                    ModifiedDate = m.ModifiedDate,
                })
                .FirstOrDefaultAsync();
            if (aiModel != null)
            {
                aiModel.Capabilities = SplitCapabilities(aiModel.CapabilitiesText);
            }
            return aiModel;
        }

        private static List<string> SplitCapabilities(string capabilities)
        {
            return capabilities.Split(AiModelConst.CAPABILITY_SEPARATOR, StringSplitOptions.RemoveEmptyEntries).ToList();
        }
    }
}
