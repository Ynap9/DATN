using Microsoft.Extensions.Options;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.External.BackgroundJob;
using sh.be.applications.Module.Construction.Jobs;
using sh.be.applications.Module.Core.Jobs;
using sh.be.applications.Module.DigitalSignature.Jobs;
using sh.be.applications.Module.Packaging.Jobs;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.Constants.Packaging;
using sh.be.shared.Settings;

namespace sh.be.api.Worker
{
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
            backgroundJobExternal.AddOrUpdateRecurring<ProjectDeadlineJob>(ProjectDeadlineConst.RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.ProjectDeadlineCheck, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SubmissionExportCleanupJob>(SubmissionConst.EXPORT_CLEANUP_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.SubmissionExportCleanup, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<PackageSessionCleanupJob>(PackageSessionConst.CLEANUP_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.PackageSessionCleanup, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<SigningBatchCleanupJob>(SigningBatchConst.CLEANUP_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.SigningBatchCleanup, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<BackgroundTaskWatchdogJob>(BackgroundTaskConst.WATCHDOG_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.BackgroundTaskWatchdog, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<BackgroundTaskCleanupJob>(BackgroundTaskConst.CLEANUP_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.BackgroundTaskCleanup, BaseService.VietnamTimeZone);
            backgroundJobExternal.AddOrUpdateRecurring<QaReturnedDailyNotificationJob>(NotificationConst.QA_RETURNED_DAILY_RECURRING_JOB_ID,
                job => job.ExecuteAsync(), _backgroundJobSettings.Jobs.QaReturnedDailyNotification, BaseService.VietnamTimeZone);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
