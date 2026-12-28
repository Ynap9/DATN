using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Module.Archive.Jobs;
using kho.be.applications.Module.Category.Jobs;
using kho.be.applications.Module.Core.Jobs;
using kho.be.applications.Module.DigitalSignature.Jobs;
using kho.be.applications.Module.Disposal.Jobs;
using kho.be.applications.Module.Packaging.Jobs;
using kho.be.applications.Module.Submission.Jobs;
using kho.be.applications.Module.Usage.Jobs;
using kho.be.shared.Constants.Archive;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Disposal;
using kho.be.shared.Constants.Search;
using kho.be.shared.Constants.Submission;
using kho.be.shared.Constants.Packaging;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;

namespace kho.be.api.Worker
{
    // Đăng ký job định kỳ với Hangfire khi khởi động; IHostedService bắt buộc trả Task nên dùng Task.CompletedTask
    public class RecurringJobRegistrar : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly BackgroundJobSettings _backgroundJobSettings;

        public RecurringJobRegistrar(IServiceProvider serviceProvider, IOptions<BackgroundJobSettings> backgroundJobSettings)
        {
            _serviceProvider = serviceProvider;
            _backgroundJobSettings = backgroundJobSettings.Value;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            if (!_backgroundJobSettings.Enabled)
            {
                return Task.CompletedTask;
            }
            using var scope = _serviceProvider.CreateScope();
            var backgroundJobExternal = scope.ServiceProvider.GetRequiredService<IBackgroundJobExternal>();
            backgroundJobExternal.AddOrUpdateRecurring<BackgroundTaskWatchdogJob>(BackgroundTaskConst.WATCHDOG_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.BackgroundTaskWatchdog, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<BackgroundTaskCleanupJob>(BackgroundTaskConst.CLEANUP_RECURRING_JOB_ID,
                job => job.Execute(), _backgroundJobSettings.Jobs.BackgroundTaskCleanup, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SigningBatchCleanupJob>(SigningBatchConst.CLEANUP_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.SigningBatchCleanup, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<PackageSessionCleanupJob>(PackageSessionConst.CLEANUP_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.PackageSessionCleanup, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<HolidayGenerateJob>(HolidayConst.GENERATE_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.HolidayGenerate, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<DisposalScanJob>(DisposalConst.SCAN_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.DisposalScan, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SubmissionDueJob>(SubmissionDueConst.RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.SubmissionDue, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<UsageCopyPurgeJob>(UsageCopyConst.PURGE_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.UsageCopyPurge, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<TrackingRemindJob>(TrackingConst.RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.TrackingRemind, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<BackupJob>(BackupConst.RECURRING_INCREMENTAL_JOB_ID,
                job => job.IncrementalAsync(), _backgroundJobSettings.Jobs.BackupIncremental, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<BackupJob>(BackupConst.RECURRING_FULL_JOB_ID,
                job => job.FullAsync(), _backgroundJobSettings.Jobs.BackupFull, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<BackupJob>(BackupConst.RECURRING_PURGE_JOB_ID,
                job => job.PurgeAsync(), _backgroundJobSettings.Jobs.BackupPurge, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SignatureCheckJob>(SignatureCheckConst.RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.SignatureCheck, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SearchIndexJob>(SearchIndexConst.RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.SearchIndex, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SearchReconcileJob>(SearchIndexConst.RECONCILE_RECURRING_JOB_ID,
                job => job.Execute(), _backgroundJobSettings.Jobs.SearchReconcile, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SearchKeywordPurgeJob>(SearchKeywordConst.PURGE_RECURRING_JOB_ID,
                job => job.Execute(), _backgroundJobSettings.Jobs.SearchKeywordPurge, BaseService.VietnamTimeZone);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
