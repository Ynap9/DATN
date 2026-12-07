using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Ai.ProjectConfigs.Entities;
using sh.be.domain.Module.Ai.ProjectConfigs.Repositories;
using sh.be.infrastructure.data.Persistence.Db;

namespace sh.be.infrastructure.data.Module.Ai.Repositories
{
    public class ProjectAiConfigRepository : IProjectAiConfigRepository
    {
        private readonly ShDbContext _shDbContext;

        public ProjectAiConfigRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Cấu hình AI chưa xoá của cặp dự án · loại văn bản (mỗi cặp tối đa một)
        public Task<ProjectAiConfig?> FindByProjectAndDocumentTypeAsync(int projectId, int documentTypeId)
        {
            return _shDbContext.ProjectAiConfigs.FirstOrDefaultAsync(c => c.ProjectId == projectId && c.DocumentTypeId == documentTypeId);
        }

        // Thêm cấu hình AI mới vào context
        public void Add(ProjectAiConfig config)
        {
            _shDbContext.ProjectAiConfigs.Add(config);
        }
    }
}
