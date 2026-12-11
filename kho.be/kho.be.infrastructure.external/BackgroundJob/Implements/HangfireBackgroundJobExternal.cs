using Hangfire;
using Hangfire.Common;
using Hangfire.States;
using kho.be.applications.Base.Dtos.BackgroundJob;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.shared.Constants.BackgroundJob;
using Microsoft.Extensions.Logging;
using System.Linq.Expressions;

namespace kho.be.infrastructure.external.BackgroundJob.Implements
{
    public class HangfireBackgroundJobExternal : IBackgroundJobExternal
    {
        private readonly JobStorage _jobStorage;
        private readonly IRecurringJobManagerV2 _recurringJobManager;
        private readonly IBackgroundJobClientV2 _backgroundJobClient;
        private readonly ILogger<HangfireBackgroundJobExternal> _logger;

        public HangfireBackgroundJobExternal(JobStorage jobStorage, IRecurringJobManagerV2 recurringJobManager, IBackgroundJobClientV2 backgroundJobClient, ILogger<HangfireBackgroundJobExternal> logger)
        {
            _jobStorage = jobStorage;
            _recurringJobManager = recurringJobManager;
            _backgroundJobClient = backgroundJobClient;
            _logger = logger;
        }

        public BackgroundJobConnectionDto CheckConnection()
        {
            try
            {
                return new BackgroundJobConnectionDto
                {
                    IsConnected = true,
                    ServerCount = _jobStorage.GetMonitoringApi().Servers().Count,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(CheckConnection)}");
                return new BackgroundJobConnectionDto
                {
                    IsConnected = false,
                    ServerCount = 0,
                };
            }
        }

        public void AddOrUpdateRecurring<TJob>(string recurringJobId, Expression<Func<TJob, Task>> job, string cron, TimeZoneInfo timeZone)
        {
            _logger.LogInformation($"{nameof(AddOrUpdateRecurring)} recurringJobId={recurringJobId}, cron={cron}, timeZone={timeZone.Id}");
            _recurringJobManager.AddOrUpdate(recurringJobId, job, cron, new RecurringJobOptions { TimeZone = timeZone });
        }

        public void AddOrUpdateRecurring<TJob>(string recurringJobId, Expression<Action<TJob>> job, string cron, TimeZoneInfo timeZone)
        {
            _logger.LogInformation($"{nameof(AddOrUpdateRecurring)} recurringJobId={recurringJobId}, cron={cron}, timeZone={timeZone.Id}");
            _recurringJobManager.AddOrUpdate(recurringJobId, job, cron, new RecurringJobOptions { TimeZone = timeZone });
        }

        // Server được tính còn sống khi nhịp sống gần hơn SERVER_ALIVE_SECONDS
        public bool HasServerForQueue(string queue)
        {
            var aliveFrom = DateTime.UtcNow.AddSeconds(-BackgroundJobConst.SERVER_ALIVE_SECONDS);
            return _jobStorage.GetMonitoringApi().Servers().Any(server => server.Queues.Contains(queue) && server.Heartbeat > aliveFrom);
        }

        public string Enqueue<TJob>(Expression<Func<TJob, Task>> job, string queue, IReadOnlyDictionary<string, string> parameters)
        {
            _logger.LogInformation($"{nameof(Enqueue)} job={typeof(TJob).Name}, queue={queue}");
            return _backgroundJobClient.Create(Job.FromExpression(job, queue), new EnqueuedState(queue),
                parameters.ToDictionary(parameter => parameter.Key, parameter => (object)parameter.Value));
        }

        public string Schedule<TJob>(Expression<Func<TJob, Task>> job, string queue, TimeSpan delay)
        {
            _logger.LogInformation($"{nameof(Schedule)} job={typeof(TJob).Name}, queue={queue}, delay={delay}");
            return _backgroundJobClient.Create(Job.FromExpression(job, queue), new ScheduledState(delay));
        }
    }
}
