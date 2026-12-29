using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Mail;
using sh.be.applications.Module.Auth.Interfaces.Queries;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;

namespace sh.be.applications.Module.Construction.Jobs
{
    public class ProjectDeadlineJob : BaseService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IProjectDeadlineNotificationRepository _projectDeadlineNotificationRepository;
        private readonly ProjectConfigDomainService _projectConfigDomainService;
        private readonly IUserQuery _userQuery;
        private readonly IMailExternal _mailExternal;
        private readonly IUserNotificationRepository _userNotificationRepository;
        private readonly INotificationService _notificationService;

        public ProjectDeadlineJob(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<ProjectDeadlineJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IProjectRepository projectRepository, IProjectDeadlineNotificationRepository projectDeadlineNotificationRepository, ProjectConfigDomainService projectConfigDomainService,
            IUserQuery userQuery, IMailExternal mailExternal, IUserNotificationRepository userNotificationRepository, INotificationService notificationService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _projectRepository = projectRepository;
            _projectDeadlineNotificationRepository = projectDeadlineNotificationRepository;
            _projectConfigDomainService = projectConfigDomainService;
            _userQuery = userQuery;
            _mailExternal = mailExternal;
            _userNotificationRepository = userNotificationRepository;
            _notificationService = notificationService;
        }

        public async Task ExecuteAsync()
        {
            _logger.LogInformation($"{nameof(ExecuteAsync)}, start");
            if (!await _projectRepository.TryLockDeadlineCheckAsync())
            {
                _logger.LogWarning($"{nameof(ExecuteAsync)}, đang có lần chạy khác");
                return;
            }

            try
            {
                var now = GetVietnamTime();
                var today = now.Date;
                var settings = await _projectConfigDomainService.GetDeadlineSettingsAsync();
                if (settings.DefaultedConfigNames.Count > 0)
                {
                    _logger.LogWarning($"{nameof(ExecuteAsync)}, thiếu hoặc sai cấu hình {string.Join(", ", settings.DefaultedConfigNames)}, dùng mặc định warningDays={settings.WarningDays}, mailEnabled={settings.IsMailEnabled}");
                }

                var projects = await _projectRepository.GetWithEndedAtByStatusesAsync(ProjectConst.DEADLINE_STATUSES);
                var expiredProjectIds = new HashSet<int>();
                await using (var transaction = await _unitOfWork.BeginTransactionAsync())
                {
                    try
                    {
                        // Khoá dự án theo Id tăng dần như các luồng khoá nhiều dự án khác để không chờ vòng nhau
                        foreach (var project in projects.OrderBy(project => project.Id))
                        {
                            // Khoá dòng Project rồi nạp lại trạng thái: import đang ghi văn bản thì chờ import commit, trạng thái người khác vừa đổi không bị ghi đè
                            await _projectRepository.LockAsync(project.Id);
                            await _projectRepository.ReloadAsync(project);
                            var oldStatus = project.Status;
                            if (!project.Expire(today, BackgroundJobConst.SYSTEM_USER, now))
                            {
                                continue;
                            }
                            AddAuditLog(AuditLogConstants.ACTION_PROJECT_EXPIRE, AuditLogConstants.ACTION_TYPE_UPDATE,
                                $"Dự án {project.Name} hết hạn (ngày kết thúc {project.EndedAt:dd/MM/yyyy})",
                                oldData: new { Status = oldStatus },
                                newData: new { project.Status },
                                userId: BackgroundJobConst.SYSTEM_USER);
                            expiredProjectIds.Add(project.Id);
                        }
                        await _unitOfWork.SaveChangesAsync();
                        await transaction.CommitAsync();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"{nameof(ExecuteAsync)}, lỗi chuyển dự án hết hạn");
                        await transaction.RollbackAsync();
                        throw;
                    }
                }

                // Thông báo trong ứng dụng không phụ thuộc công tắc / người nhận mail nên chạy trước nhánh mail; dự án đã có tin hôm nay
                // thì bỏ qua để job chạy lại trong ngày không phát lần hai
                var notifiedTodayProjectIds = (await _userNotificationRepository.GetNotifiedProjectIdsAsync(NotificationConst.TYPE_PROJECT_DEADLINE, today)).ToHashSet();
                foreach (var project in projects.Where(project => !notifiedTodayProjectIds.Contains(project.Id)))
                {
                    var deadlineType = ProjectDomainService.ClassifyDeadlineMilestone(project, today, settings.WarningDays, expiredProjectIds.Contains(project.Id));
                    if (deadlineType == null)
                    {
                        continue;
                    }
                    await _notificationService.NotifyAsync(new NotifyRequestDto
                    {
                        Type = NotificationConst.TYPE_PROJECT_DEADLINE,
                        ProjectId = project.Id,
                        MemberRoles = [RoleConstants.ROLE_LEADER],
                        IncludeAdmins = true,
                        DeadlineType = deadlineType,
                        EndedAt = project.EndedAt,
                        DaysLeft = ProjectDomainService.CalculateDeadlineDaysLeft(project.EndedAt!.Value, today),
                    });
                }

                if (!settings.IsMailEnabled)
                {
                    _logger.LogInformation($"{nameof(ExecuteAsync)}, end, expiredProjectCount={expiredProjectIds.Count}, mail tắt");
                    return;
                }

                var notifiedProjects = projects
                    .Select(project => (Project: project, NotificationType: ProjectDomainService.ClassifyDeadline(project, today, settings.WarningDays)))
                    .Where(notifiedProject => notifiedProject.NotificationType.HasValue)
                    .ToList();
                if (notifiedProjects.Count == 0)
                {
                    _logger.LogInformation($"{nameof(ExecuteAsync)}, end, expiredProjectCount={expiredProjectIds.Count}, không có dự án cần báo");
                    return;
                }

                var recipients = await _userQuery.GetEmailsByRoleNamesAsync([RoleConstants.ROLE_SUPER_ADMIN, RoleConstants.ROLE_ADMIN]);
                if (recipients.Count == 0)
                {
                    _logger.LogWarning($"{nameof(ExecuteAsync)}, end, expiredProjectCount={expiredProjectIds.Count}, không có người nhận mail");
                    return;
                }

                var closedMailKeys = await _projectDeadlineNotificationRepository.GetClosedMailKeysAsync(notifiedProjects.Select(notifiedProject => notifiedProject.Project.Id).ToList(), today);
                var sentMailCount = 0;
                var failedMailCount = 0;
                foreach (var (project, notificationType) in notifiedProjects)
                {
                    var endedAt = project.EndedAt!.Value.Date;
                    var daysLeft = ProjectDomainService.CalculateDeadlineDaysLeft(endedAt, today);
                    var subject = ProjectDomainService.BuildDeadlineMailSubject(notificationType!.Value, project.Name);
                    foreach (var recipient in recipients)
                    {
                        if (!closedMailKeys.Add(ProjectDomainService.BuildDeadlineSentKey(project.Id, notificationType.Value, endedAt, recipient)))
                        {
                            continue;
                        }

                        var notification = ProjectDeadlineNotification.Create(project.Id, project.Name, notificationType.Value, endedAt, daysLeft,
                            recipient, subject, BackgroundJobConst.SYSTEM_USER, GetVietnamTime());
                        // Lưu trước khi gửi: tiến trình tắt giữa chừng thì lần chạy sau không gửi lại mail đã đi
                        _projectDeadlineNotificationRepository.Add(notification);
                        await _unitOfWork.SaveChangesAsync();
                        try
                        {
                            await _mailExternal.SendProjectDeadlineAsync(recipient, subject, project.Name, endedAt, daysLeft, notificationType.Value);
                            sentMailCount++;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"{nameof(ExecuteAsync)}, gửi mail lỗi, projectId={project.Id}, toAddress={recipient}");
                            notification.MarkFailed(ex.Message);
                            await _unitOfWork.SaveChangesAsync();
                            failedMailCount++;
                        }
                    }
                }

                _logger.LogInformation($"{nameof(ExecuteAsync)}, end, expiredProjectCount={expiredProjectIds.Count}, sentMailCount={sentMailCount}, failedMailCount={failedMailCount}");
            }
            finally
            {
                await _projectRepository.ReleaseDeadlineCheckLockAsync();
            }
        }
    }
}
