using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.domain.Base;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Core.Jobs
{
    public class BackgroundTaskCleanupJob : BaseService
    {
        private readonly IBackgroundTaskRepository _backgroundTaskRepository;

        public BackgroundTaskCleanupJob(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<BackgroundTaskCleanupJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundTaskRepository backgroundTaskRepository
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _backgroundTaskRepository = backgroundTaskRepository;
        }

        // Xoá tác vụ Thành công / Lỗi đã kết thúc quá số ngày giữ lại
        public async Task ExecuteAsync()
        {
            var now = GetVietnamTime();
            var deletedCount = await _backgroundTaskRepository.DeleteFinishedBeforeAsync(now.AddDays(-BackgroundTaskConst.RETENTION_DAYS));
            _logger.LogInformation($"{nameof(ExecuteAsync)}, now={now:yyyyMMddHHmm}, deletedCount={deletedCount}");
        }
    }
}
