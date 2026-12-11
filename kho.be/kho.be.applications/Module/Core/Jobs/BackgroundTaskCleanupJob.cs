using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Core.Jobs
{
    public class BackgroundTaskCleanupJob : BaseService
    {
        public BackgroundTaskCleanupJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackgroundTaskCleanupJob> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Xoá cứng tác vụ Thành công / Lỗi đã kết thúc và thông báo đã tạo quá số ngày giữ lại
        public void Execute()
        {
            var now = GetVietnamTime();
            var finishedBefore = now.AddDays(-BackgroundTaskConst.RETENTION_DAYS);
            var deletedCount = _khoDbContext.BackgroundTasks
                .Where(t => (t.Status == BackgroundTaskConst.STATUS_SUCCEEDED || t.Status == BackgroundTaskConst.STATUS_FAILED) && t.FinishedDate < finishedBefore)
                .ExecuteDelete();
            var createdBefore = now.AddDays(-NotificationConst.RETENTION_DAYS);
            var deletedNotificationCount = _khoDbContext.UserNotifications
                .Where(n => n.CreatedDate < createdBefore)
                .ExecuteDelete();
            _logger.LogInformation($"{nameof(Execute)} now={now:yyyyMMddHHmm}, deletedCount={deletedCount}, deletedNotificationCount={deletedNotificationCount}");
        }
    }
}
