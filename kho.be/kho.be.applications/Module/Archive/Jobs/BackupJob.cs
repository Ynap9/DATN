using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Archive.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Archive;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Archive.Jobs
{
    public class BackupJob : BaseService
    {
        private readonly IBackupService _backupService;

        public BackupJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackupJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackupService backupService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backupService = backupService;
        }

        // Hằng ngày (TT05 Đ30.3a): lượt Gia tăng, tự nâng thành Đầy đủ khi chưa có lượt Đầy đủ Đạt làm nền
        public async Task IncrementalAsync()
        {
            await _backupService.RunScheduled(BackupConst.KIND_INCREMENTAL);
        }

        // Ngày 1 hằng tháng (Đ30.3b–c): lượt Đầy đủ, tự nâng thành lượt 03 năm khi tới kỳ
        public async Task FullAsync()
        {
            await _backupService.RunScheduled(BackupConst.KIND_MONTHLY_FULL);
        }

        // Hằng ngày: dọn bản sao lưu hết hạn giữ, chốt Lỗi lượt mất nhịp sống
        public async Task PurgeAsync()
        {
            var result = await _backupService.Purge();
            _logger.LogInformation($"{nameof(PurgeAsync)} purged={result.PurgedCount}, recovered={result.RecoveredCount}");
        }
    }
}
