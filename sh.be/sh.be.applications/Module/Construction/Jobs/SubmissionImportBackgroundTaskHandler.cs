using sh.be.applications.Base.Interfaces.External.SignalR;
using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Operation;
using sh.be.shared.Constants.SignalR;
using System.Text.Json;

namespace sh.be.applications.Module.Construction.Jobs
{
    // Kind SUBMISSION_IMPORT: chạy import Google Sheet / Excel theo Source + Mode của tác vụ, quyền kiểm theo người tạo tác vụ
    public class SubmissionImportBackgroundTaskHandler : IBackgroundTaskHandler
    {
        private readonly ISubmissionService _submissionService;
        private readonly IProjectMemberRepository _projectMemberRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly ISignalRExternal _signalRExternal;
        private readonly INotificationService _notificationService;

        public SubmissionImportBackgroundTaskHandler(ISubmissionService submissionService, IProjectMemberRepository projectMemberRepository, IProjectRepository projectRepository,
            IRoleRepository roleRepository, ISignalRExternal signalRExternal, INotificationService notificationService)
        {
            _submissionService = submissionService;
            _projectMemberRepository = projectMemberRepository;
            _projectRepository = projectRepository;
            _roleRepository = roleRepository;
            _signalRExternal = signalRExternal;
            _notificationService = notificationService;
        }

        public string Queue => BackgroundJobConst.QUEUE_IMPORT;
        public string SucceededNotificationType => NotificationConst.TYPE_IMPORT_DONE;
        public string FailedNotificationType => NotificationConst.TYPE_IMPORT_FAILED;
        public List<string> NotifiedMemberRoles => [.. ProjectMemberConst.ROLES];
        public bool NotifiesAdminsOnSuccess => true;
        public bool SucceedsInOwnTransaction => true;

        // Import tự chốt Thành công trong transaction ghi dữ liệu nên không trả kết quả cho job chung
        public async Task<object?> ExecuteAsync(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var parameters = JsonSerializer.Deserialize<SubmissionImportParametersDto>(backgroundTask.ParametersJson)!;
            var userId = backgroundTask.CreatedByUserId;
            var taskId = backgroundTask.Id;
            var request = parameters.Request;
            var import = (parameters.Source, parameters.Mode) switch
            {
                (SubmissionConst.IMPORT_SOURCE_GOOGLE, SubmissionConst.IMPORT_MODE_APPEND) =>
                    _submissionService.ImportAppendFromJob(request.Deserialize<ImportSheetSubmissionDto>()!, userId, taskId, progress),
                (SubmissionConst.IMPORT_SOURCE_GOOGLE, SubmissionConst.IMPORT_MODE_BLANK) =>
                    _submissionService.ImportBlankFromJob(request.Deserialize<ImportSheetSubmissionDto>()!, userId, taskId, progress),
                (SubmissionConst.IMPORT_SOURCE_GOOGLE, SubmissionConst.IMPORT_MODE_OVERWRITE) =>
                    _submissionService.ImportOverwriteFromJob(request.Deserialize<ImportOverwriteSubmissionDto>()!, userId, taskId, progress),
                (SubmissionConst.IMPORT_SOURCE_EXCEL, SubmissionConst.IMPORT_MODE_APPEND) =>
                    _submissionService.ImportExcelAppendFromJob(request.Deserialize<ImportExcelSubmissionDto>()!, userId, taskId, progress),
                (SubmissionConst.IMPORT_SOURCE_EXCEL, SubmissionConst.IMPORT_MODE_BLANK) =>
                    _submissionService.ImportExcelBlankFromJob(request.Deserialize<ImportExcelSubmissionDto>()!, userId, taskId, progress),
                (SubmissionConst.IMPORT_SOURCE_EXCEL, SubmissionConst.IMPORT_MODE_OVERWRITE) =>
                    _submissionService.ImportExcelOverwriteFromJob(request.Deserialize<ImportExcelOverwriteSubmissionDto>()!, userId, taskId, progress),
                _ => throw new InvalidOperationException($"Import không hỗ trợ Source={parameters.Source}, Mode={parameters.Mode}"),
            };
            await import;
            return null;
        }

        // Đẩy PairImportChanged tới thành viên cặp, Leader dự án và Admin (không kèm lỗi); lần chạy đầu còn phát thông báo import đang chạy
        public async Task OnRunningChangedAsync(BackgroundTask backgroundTask, bool isRunning)
        {
            var projectId = backgroundTask.ProjectId!.Value;
            var documentTypeId = backgroundTask.DocumentTypeId!.Value;
            var recipientUserIds = (await _projectMemberRepository.GetActiveMembersAsync(projectId, documentTypeId)).Select(m => m.UserId)
                .Concat(await _projectRepository.GetActiveLeaderUserIdsAsync(projectId))
                .Concat(await _roleRepository.GetAdminUserIdsAsync())
                .Distinct();
            var payload = new PairImportChangedDto
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                IsRunning = isRunning,
                TaskId = backgroundTask.Id,
                FinishedDate = backgroundTask.FinishedDate,
            };
            foreach (var userId in recipientUserIds)
            {
                await _signalRExternal.SendToUserAsync(userId, SignalRConst.EVENT_PAIR_IMPORT_CHANGED, payload);
            }

            // Lần thử lại không báo lại; người chạy import không nhận tin về thao tác của chính mình
            if (isRunning && backgroundTask.Attempt == 0)
            {
                await _notificationService.NotifyAsync(BuildStartedNotifyRequest(backgroundTask));
            }
        }

        // Tin import đang chạy: mọi thành viên cặp + Admin trừ người chạy; câu quản lý chỉ Admin, Leader khác nhận câu như thành viên
        public static NotifyRequestDto BuildStartedNotifyRequest(BackgroundTask backgroundTask)
        {
            return new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_IMPORT_STARTED,
                ProjectId = backgroundTask.ProjectId,
                DocumentTypeId = backgroundTask.DocumentTypeId,
                MemberRoles = [.. ProjectMemberConst.ROLES],
                IncludeAdmins = true,
                ActorUserId = backgroundTask.CreatedByUserId,
                ExcludeActor = true,
                IsManagerTextActorOnly = true,
            };
        }
    }
}
