using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Queries;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Core.Jobs
{
    public class QaReturnedDailyNotificationJob : BaseService
    {
        private readonly INotificationQuery _notificationQuery;
        private readonly IRoleRepository _roleRepository;
        private readonly INotificationService _notificationService;

        public QaReturnedDailyNotificationJob(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<QaReturnedDailyNotificationJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            INotificationQuery notificationQuery, IRoleRepository roleRepository, INotificationService notificationService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _notificationQuery = notificationQuery;
            _roleRepository = roleRepository;
            _notificationService = notificationService;
        }

        // Mỗi Leader một dòng tổng hợp QA trả lại hôm nay ở các dự án mình được phân; ngày trống không gửi, Admin không nhận
        public async Task ExecuteAsync()
        {
            var today = GetVietnamTime().Date;
            var rows = await _notificationQuery.GetQaReturnedDailyAsync(today, today.AddDays(1));
            var adminUserIds = (await _roleRepository.GetAdminUserIdsAsync()).ToHashSet();
            var rowsByLeader = rows.Where(r => !adminUserIds.Contains(r.LeaderUserId)).GroupBy(r => r.LeaderUserId).ToList();
            _logger.LogInformation($"{nameof(ExecuteAsync)}, date={today:yyyyMMdd}, leaderCount={rowsByLeader.Count}");
            foreach (var leaderRows in rowsByLeader)
            {
                await _notificationService.NotifyAsync(new NotifyRequestDto
                {
                    Type = NotificationConst.TYPE_QA_RETURNED_DAILY,
                    UserIds = [leaderRows.Key],
                    ProjectCounts = leaderRows
                        .OrderByDescending(r => r.SubmissionCount)
                        .ThenBy(r => r.ProjectName)
                        .Select(r => new NotificationProjectCountDto { ProjectName = r.ProjectName, SubmissionCount = r.SubmissionCount })
                        .ToList(),
                });
            }
        }
    }
}
