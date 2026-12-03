using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;

namespace sh.be.infrastructure.data.Module.Core.Repositories
{
    public class BackgroundTaskRepository : IBackgroundTaskRepository
    {
        private readonly ShDbContext _shDbContext;

        public BackgroundTaskRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Tác vụ theo id (tracked)
        public Task<BackgroundTask?> FindByIdAsync(int id)
        {
            return _shDbContext.BackgroundTasks.FirstOrDefaultAsync(t => t.Id == id);
        }

        // Đọc lại tác vụ đang theo dõi từ DB, bỏ thay đổi chưa lưu
        public Task ReloadAsync(BackgroundTask backgroundTask)
        {
            return _shDbContext.Entry(backgroundTask).ReloadAsync();
        }

        // Chốt Thành công tác vụ còn Đang chạy bằng một câu UPDATE có điều kiện (các cột như BackgroundTask.Succeed), chạy trong transaction
        // đang mở của DbContext; false khi tác vụ đã bị chốt trước (watchdog) hoặc không còn
        public async Task<bool> TrySucceedRunningAsync(int id, string? resultJson, DateTime finishedDate)
        {
            var updatedCount = await _shDbContext.BackgroundTasks
                .Where(t => t.Id == id && t.Status == BackgroundTaskConst.STATUS_RUNNING)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.Status, BackgroundTaskConst.STATUS_SUCCEEDED)
                    .SetProperty(t => t.Progress, BackgroundTaskConst.PROGRESS_DONE)
                    .SetProperty(t => t.ResultJson, resultJson)
                    .SetProperty(t => t.ErrorMessage, (string?)null)
                    .SetProperty(t => t.ErrorDetail, (string?)null)
                    .SetProperty(t => t.ExclusiveKey, (string?)null)
                    .SetProperty(t => t.FinishedDate, finishedDate)
                    .SetProperty(t => t.HeartbeatDate, finishedDate));
            return updatedCount > 0;
        }

        // Id tác vụ người dùng đã tạo bằng requestId này
        public Task<int?> FindIdByRequestAsync(string createdByUserId, Guid requestId)
        {
            return _shDbContext.BackgroundTasks
                .Where(t => t.CreatedByUserId == createdByUserId && t.RequestId == requestId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();
        }

        // Id tác vụ đang giữ khoá độc quyền
        public Task<int?> FindIdByExclusiveKeyAsync(string exclusiveKey)
        {
            return _shDbContext.BackgroundTasks
                .Where(t => t.ExclusiveKey == exclusiveKey)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();
        }

        // Thêm và lưu tác vụ; trùng requestId hoặc khoá độc quyền (kể cả hai request chạy song song) thì bỏ bản vừa thêm, trả false
        public async Task<bool> TryAddAsync(BackgroundTask backgroundTask)
        {
            _shDbContext.BackgroundTasks.Add(backgroundTask);
            try
            {
                await _shDbContext.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation })
            {
                _shDbContext.Entry(backgroundTask).State = EntityState.Detached;
                return false;
            }
        }

        // Tác vụ Đang chạy có nhịp sống cuối (chưa báo lần nào thì lấy lúc bắt đầu) trước mốc (tracked)
        public Task<List<BackgroundTask>> GetRunningWithoutHeartbeatSinceAsync(DateTime heartbeatBefore)
        {
            return _shDbContext.BackgroundTasks
                .Where(t => t.Status == BackgroundTaskConst.STATUS_RUNNING && (t.HeartbeatDate ?? t.StartedDate ?? t.CreatedDate) < heartbeatBefore)
                .ToListAsync();
        }

        // Tác vụ Chờ tạo trước mốc (tracked)
        public Task<List<BackgroundTask>> GetWaitingCreatedBeforeAsync(DateTime createdBefore)
        {
            return _shDbContext.BackgroundTasks
                .Where(t => t.Status == BackgroundTaskConst.STATUS_WAITING && t.CreatedDate < createdBefore)
                .ToListAsync();
        }

        // Xoá cứng tác vụ Thành công / Lỗi kết thúc trước mốc, trả số dòng đã xoá
        public Task<int> DeleteFinishedBeforeAsync(DateTime finishedBefore)
        {
            return _shDbContext.BackgroundTasks
                .Where(t => (t.Status == BackgroundTaskConst.STATUS_SUCCEEDED || t.Status == BackgroundTaskConst.STATUS_FAILED) && t.FinishedDate < finishedBefore)
                .ExecuteDeleteAsync();
        }
    }
}
