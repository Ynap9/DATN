using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Ai.Models.Entities;
using sh.be.domain.Module.Ai.Models.Repositories;
using sh.be.infrastructure.data.Persistence.Db;

namespace sh.be.infrastructure.data.Module.Ai.Repositories
{
    public class AiModelRepository : IAiModelRepository
    {
        private readonly ShDbContext _shDbContext;

        public AiModelRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Nạp model chưa xoá để sửa / xoá
        public Task<AiModel?> FindByIdAsync(int id)
        {
            return _shDbContext.AiModels.FirstOrDefaultAsync(m => m.Id == id);
        }

        // Mã model duy nhất toàn hệ thống trong các model chưa xoá
        public Task<bool> ExistsByCodeAsync(string code)
        {
            return _shDbContext.AiModels.AnyAsync(m => m.Code == code);
        }

        // Model đang là model chính hoặc dự phòng của một cấu hình AI dự án chưa xoá
        public Task<bool> IsUsedByProjectAsync(int id)
        {
            return _shDbContext.ProjectAiConfigs.AnyAsync(c => c.PrimaryModelId == id || c.FallbackModelId == id);
        }

        // Thêm model mới vào context, lưu khi SaveChanges
        public void Add(AiModel aiModel)
        {
            _shDbContext.AiModels.Add(aiModel);
        }

        // Đánh dấu model đã đổi, lưu khi SaveChanges
        public void Update(AiModel aiModel)
        {
            _shDbContext.AiModels.Update(aiModel);
        }
    }
}
