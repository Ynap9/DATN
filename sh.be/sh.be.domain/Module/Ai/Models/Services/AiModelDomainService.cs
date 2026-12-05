using sh.be.domain.Module.Ai.Models.Entities;
using sh.be.domain.Module.Ai.Models.Repositories;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Ai.Models.Services
{
    public class AiModelDomainService
    {
        private readonly IAiModelRepository _aiModelRepository;

        public AiModelDomainService(IAiModelRepository aiModelRepository)
        {
            _aiModelRepository = aiModelRepository;
        }

        public async Task EnsureUniqueCodeAsync(string code)
        {
            if (await _aiModelRepository.ExistsByCodeAsync(code))
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorModelCodeExists);
            }
        }

        public async Task EnsureCanDeactivateAsync(AiModel aiModel, bool newIsActive)
        {
            if (aiModel.IsActive && !newIsActive && await _aiModelRepository.IsUsedByProjectAsync(aiModel.Id))
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorModelInUse);
            }
        }

        public async Task EnsureDeletableAsync(AiModel aiModel)
        {
            if (await _aiModelRepository.IsUsedByProjectAsync(aiModel.Id))
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorModelInUse);
            }
        }
    }
}
