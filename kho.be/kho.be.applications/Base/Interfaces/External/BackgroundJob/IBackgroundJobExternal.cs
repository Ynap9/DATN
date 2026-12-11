using kho.be.applications.Base.Dtos.BackgroundJob;
using System.Linq.Expressions;

namespace kho.be.applications.Base.Interfaces.External.BackgroundJob
{
    public interface IBackgroundJobExternal
    {
        BackgroundJobConnectionDto CheckConnection();
        void AddOrUpdateRecurring<TJob>(string recurringJobId, Expression<Func<TJob, Task>> job, string cron, TimeZoneInfo timeZone);
        // Job định kỳ có thân đồng bộ (không gọi thư viện async)
        void AddOrUpdateRecurring<TJob>(string recurringJobId, Expression<Action<TJob>> job, string cron, TimeZoneInfo timeZone);
        // Có server nào đang nghe queue này không; không có thì job xếp vào sẽ nằm chờ mãi
        bool HasServerForQueue(string queue);
        string Enqueue<TJob>(Expression<Func<TJob, Task>> job, string queue, IReadOnlyDictionary<string, string> parameters);
        string Schedule<TJob>(Expression<Func<TJob, Task>> job, string queue, TimeSpan delay);
    }
}
