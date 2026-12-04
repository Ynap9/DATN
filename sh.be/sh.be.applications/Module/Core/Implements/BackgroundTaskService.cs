using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.BackgroundJob;
using sh.be.applications.Base.Interfaces.External.SignalR;
using sh.be.applications.Module.Core.Dtos.BackgroundTask;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Queries;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.applications.Module.Core.Jobs;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.SignalR;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Core.Implements
{
    public class BackgroundTaskService : BaseService, IBackgroundTaskService
    {
        private readonly IBackgroundTaskRepository _backgroundTaskRepository;
        private readonly IBackgroundTaskQuery _backgroundTaskQuery;
        private readonly IRoleRepository _roleRepository;
        private readonly IBackgroundJobExternal _backgroundJobExternal;
        private readonly IServiceProvider _serviceProvider;
        private readonly IProjectRepository _projectRepository;
        private readonly ISignalRExternal _signalRExternal;
        private readonly INotificationService _notificationService;

        public BackgroundTaskService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<BackgroundTaskService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundTaskRepository backgroundTaskRepository, IBackgroundTaskQuery backgroundTaskQuery, IRoleRepository roleRepository,
            IBackgroundJobExternal backgroundJobExternal, IServiceProvider serviceProvider, IProjectRepository projectRepository, ISignalRExternal signalRExternal,
            INotificationService notificationService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _backgroundTaskRepository = backgroundTaskRepository;
            _backgroundTaskQuery = backgroundTaskQuery;
            _roleRepository = roleRepository;
            _backgroundJobExternal = backgroundJobExternal;
            _serviceProvider = serviceProvider;
            _projectRepository = projectRepository;
            _signalRExternal = signalRExternal;
            _notificationService = notificationService;
        }

        // Tạo tác vụ nền rồi đưa vào queue của Kind; gửi lại cùng requestId trả tác vụ cũ, khoá độc quyền đang có người giữ thì 212
        public async Task<int> EnqueueAsync(string kind, int? projectId, int? documentTypeId, Guid requestId, object parameters, string? exclusiveKey)
        {
            var currentUserId = getCurrentUserId();
            _logger.LogInformation($"{nameof(EnqueueAsync)}, kind={kind}, projectId={projectId}, documentTypeId={documentTypeId}, requestId={requestId}, exclusiveKey={exclusiveKey}, userId={currentUserId}");
            var queue = _serviceProvider.GetRequiredKeyedService<IBackgroundTaskHandler>(kind).Queue;
            if (!_backgroundJobExternal.HasServerForQueue(queue))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }

            var backgroundTask = BackgroundTask.Create(kind, projectId, documentTypeId, currentUserId, requestId, BackgroundTaskConst.MAX_ATTEMPTS,
                JsonSerializer.Serialize(parameters), exclusiveKey, GetVietnamTime());
            if (!await _backgroundTaskRepository.TryAddAsync(backgroundTask))
            {
                var existingTaskId = await _backgroundTaskRepository.FindIdByRequestAsync(currentUserId, requestId);
                if (existingTaskId != null)
                {
                    return existingTaskId.Value;
                }
                var runningTaskId = exclusiveKey != null ? await _backgroundTaskRepository.FindIdByExclusiveKeyAsync(exclusiveKey) : null;
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskRunning,
                    runningTaskId != null ? String.Format(BackgroundTaskConst.RUNNING_MESSAGE_FORMAT, runningTaskId) : null);
            }

            // Không đưa được vào Hangfire thì chốt Lỗi ngay để nhả khoá độc quyền, không bắt cặp chờ watchdog
            try
            {
                backgroundTask.AssignHangfireJob(_backgroundJobExternal.Enqueue<BackgroundTaskJob>(job => job.ExecuteAsync(backgroundTask.Id), queue,
                    new Dictionary<string, string>()));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(EnqueueAsync)}, taskId={backgroundTask.Id}");
                backgroundTask.Fail(ErrorMessages.GetMessage(ErrorCodes.CoreErrorBackgroundJobUnavailable), ex.ToString(), GetVietnamTime());
                await _unitOfWork.SaveChangesAsync();
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundJobUnavailable);
            }
            await _unitOfWork.SaveChangesAsync();
            return backgroundTask.Id;
        }

        // Chốt Thành công tác vụ ngay trong transaction ghi dữ liệu của handler (gọi trước Commit): dữ liệu và trạng thái cùng lưu hoặc cùng bỏ.
        // Tác vụ đã bị chốt trước đó (watchdog chuyển Lỗi) thì ném lỗi để handler Rollback, không ghi dữ liệu của tác vụ đã đóng
        public async Task SucceedInTransactionAsync(int backgroundTaskId, object? result)
        {
            _logger.LogInformation($"{nameof(SucceedInTransactionAsync)}, taskId={backgroundTaskId}");
            if (!await _backgroundTaskRepository.TrySucceedRunningAsync(backgroundTaskId, result != null ? JsonSerializer.Serialize(result) : null, GetVietnamTime()))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskClosed);
            }
        }

        // Danh sách tác vụ: Admin xem hết, người khác chỉ tác vụ của dự án mình là Leader đang hoạt động
        public async Task<BaseResponsePagingDto<ViewBackgroundTaskDto>> FindPaging(FindPagingBackgroundTaskDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)}, dto={JsonSerializer.Serialize(dto)}");
            return await _backgroundTaskQuery.FindPaging(dto, await GetLeaderScopeUserIdAsync());
        }

        // Chi tiết tác vụ trong phạm vi xem như danh sách; ngoài phạm vi báo không tồn tại
        public async Task<FindBackgroundTaskByIdDto> FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)}, id={id}");
            var backgroundTask = await _backgroundTaskQuery.FindById(id, await GetLeaderScopeUserIdAsync());
            if (backgroundTask == null)
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskNotFound);
            }
            return backgroundTask;
        }

        // Tạo tác vụ kiểm thử DEV_DELAY
        public Task<int> CreateDevDelayAsync(CreateDevDelayBackgroundTaskDto dto)
        {
            var parameters = new DevDelayParametersDto
            {
                Seconds = dto.Seconds,
                FailTimes = dto.FailTimes,
            };
            return EnqueueAsync(BackgroundTaskConst.KIND_DEV_DELAY, dto.ProjectId, dto.DocumentTypeId, dto.RequestId, parameters, dto.ExclusiveKey);
        }

        // Người nhận BackgroundTaskUpdated: người tạo, Leader đang hoạt động của dự án, Admin (SignalR bỏ qua người không online)
        public async Task<List<string>> GetUpdatedRecipientUserIdsAsync(BackgroundTask backgroundTask)
        {
            var recipientUserIds = await _roleRepository.GetAdminUserIdsAsync();
            recipientUserIds.Add(backgroundTask.CreatedByUserId);
            if (backgroundTask.ProjectId != null)
            {
                recipientUserIds.AddRange(await _projectRepository.GetActiveLeaderUserIdsAsync(backgroundTask.ProjectId.Value));
            }
            return recipientUserIds.Distinct().ToList();
        }

        // Đẩy BackgroundTaskUpdated theo trạng thái đã lưu của tác vụ; lỗi đẩy SignalR chỉ ghi log, không làm hỏng tác vụ
        public async Task SendUpdatedAsync(BackgroundTask backgroundTask, IReadOnlyCollection<string> recipientUserIds)
        {
            var payload = new ViewBackgroundTaskUpdatedDto
            {
                Id = backgroundTask.Id,
                Kind = backgroundTask.Kind,
                Status = backgroundTask.Status,
                Progress = backgroundTask.Progress,
                ProgressText = backgroundTask.ProgressText,
                ProjectId = backgroundTask.ProjectId,
                DocumentTypeId = backgroundTask.DocumentTypeId,
            };
            try
            {
                foreach (var userId in recipientUserIds)
                {
                    await _signalRExternal.SendToUserAsync(userId, SignalRConst.EVENT_BACKGROUND_TASK_UPDATED, payload);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(SendUpdatedAsync)}, taskId={backgroundTask.Id}");
            }
        }

        // Báo handler tác vụ bắt đầu chạy / đã chốt; lỗi chỉ ghi log, không làm hỏng tác vụ
        public async Task NotifyRunningChangedAsync(BackgroundTask backgroundTask, IBackgroundTaskHandler handler, bool isRunning)
        {
            try
            {
                await handler.OnRunningChangedAsync(backgroundTask, isRunning);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(NotifyRunningChangedAsync)}, taskId={backgroundTask.Id}, isRunning={isRunning}");
            }
        }

        // Tác vụ đã chốt: báo handler thôi chạy, rồi báo người tạo và thành viên cặp theo vai trò handler khai, Type theo handler;
        // lỗi (hoặc thành công khi handler khai) thì mọi Admin nhận thêm dòng có BackgroundTaskId; câu quản lý chỉ cho người tạo và Admin
        public async Task NotifyFinishedAsync(BackgroundTask backgroundTask, IBackgroundTaskHandler handler)
        {
            await NotifyRunningChangedAsync(backgroundTask, handler, false);
            await _notificationService.NotifyAsync(BuildFinishedNotifyRequest(backgroundTask, handler));
        }

        // Yêu cầu thông báo kết quả của tác vụ đã chốt (job và watchdog dùng chung)
        public static NotifyRequestDto BuildFinishedNotifyRequest(BackgroundTask backgroundTask, IBackgroundTaskHandler handler)
        {
            var isSucceeded = backgroundTask.Status == BackgroundTaskConst.STATUS_SUCCEEDED;
            return new NotifyRequestDto
            {
                Type = isSucceeded ? handler.SucceededNotificationType : handler.FailedNotificationType,
                ProjectId = backgroundTask.ProjectId,
                DocumentTypeId = backgroundTask.DocumentTypeId,
                BackgroundTaskId = backgroundTask.Id,
                UserIds = [backgroundTask.CreatedByUserId],
                MemberRoles = handler.NotifiedMemberRoles,
                IncludeAdmins = !isSucceeded || handler.NotifiesAdminsOnSuccess,
                ActorUserId = backgroundTask.CreatedByUserId,
                IsManagerTextActorOnly = true,
                ErrorMessage = backgroundTask.ErrorMessage,
            };
        }

        // Admin trả null (không giới hạn), người khác trả userId để lọc theo dự án mình là Leader
        private async Task<string?> GetLeaderScopeUserIdAsync()
        {
            var currentUserId = getCurrentUserId();
            return PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId)) ? null : currentUserId;
        }
    }
}
