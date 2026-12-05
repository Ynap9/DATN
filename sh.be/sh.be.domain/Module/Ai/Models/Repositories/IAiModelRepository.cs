using sh.be.domain.Module.Ai.Models.Entities;

namespace sh.be.domain.Module.Ai.Models.Repositories
{
    public interface IAiModelRepository
    {
        Task<AiModel?> FindByIdAsync(int id);
        Task<bool> ExistsByCodeAsync(string code);
        Task<bool> IsUsedByProjectAsync(int id);
        void Add(AiModel aiModel);
        void Update(AiModel aiModel);
    }
}
