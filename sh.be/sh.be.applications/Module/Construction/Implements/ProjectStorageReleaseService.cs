using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Module.Construction.Dtos.Project;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Construction.Implements
{
    public class ProjectStorageReleaseService : BaseService, IProjectStorageReleaseService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly ISubmissionRepository _submissionRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IBackgroundTaskRepository _backgroundTaskRepository;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IFileStorageExternal _fileStorageExternal;

        public ProjectStorageReleaseService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<ProjectStorageReleaseService> logger,
            IRequestContext requestContext, TimeProvider timeProvider, IProjectRepository projectRepository, ISubmissionRepository submissionRepository,
            IRoleRepository roleRepository, IBackgroundTaskRepository backgroundTaskRepository, IBackgroundTaskService backgroundTaskService, IFileStorageExternal fileStorageExternal
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _projectRepository = projectRepository;
            _submissionRepository = submissionRepository;
            _roleRepository = roleRepository;
            _backgroundTaskRepository = backgroundTaskRepository;
            _backgroundTaskService = backgroundTaskService;
            _fileStorageExternal = fileStorageExternal;
        }

        // Xem trước giải phóng kho: đếm file sẽ xoá / đã xoá / bỏ qua theo link, không tính dung lượng, không ghi gì
        public async Task<ViewProjectStorageReleasePreviewDto> Preview(int projectId)
        {
            _logger.LogInformation($"{nameof(Preview)}, projectId={projectId}");
            await EnsureCanReleaseAsync(projectId, getCurrentUserId());
            var view = new ViewProjectStorageReleasePreviewDto
            {
                RunningBackgroundTaskId = await _backgroundTaskRepository.FindIdByExclusiveKeyAsync(String.Format(ProjectStorageReleaseConst.EXCLUSIVE_KEY_FORMAT, projectId)),
            };
            foreach (var link in await _submissionRepository.GetStorageLinkStatesAsync(projectId))
            {
                view.SignedDocuments += link.SignedCount;
                view.UnsignedDocuments += link.SubmissionCount - link.SignedCount;
                switch (ProjectDomainService.ClassifyStorageLink(link, _fileStorageExternal.TryGetObjectKey(link.FileUrl) != null))
                {
                    case ProjectStorageReleaseConst.LINK_RELEASABLE:
                        view.ReleasableFiles++;
                        break;
                    case ProjectStorageReleaseConst.LINK_RELEASED:
                        view.AlreadyReleasedFiles++;
                        break;
                    case ProjectStorageReleaseConst.LINK_EXTERNAL:
                        view.ExternalLinkDocuments += link.SignedCount;
                        break;
                    case ProjectStorageReleaseConst.LINK_SHARED:
                        view.SharedFiles++;
                        break;
                }
            }
            return view;
        }

        // Bắt đầu giải phóng kho: kiểm Admin + dự án Đã xong rồi tạo tác vụ nền khoá theo dự án (đang có tác vụ → 212)
        public async Task<ViewStartProjectStorageReleaseDto> Start(int projectId, StartProjectStorageReleaseDto dto)
        {
            _logger.LogInformation($"{nameof(Start)}, projectId={projectId}, requestId={dto.RequestId}");
            var project = await EnsureCanReleaseAsync(projectId, getCurrentUserId());
            var backgroundTaskId = await _backgroundTaskService.EnqueueAsync(BackgroundTaskConst.KIND_PROJECT_STORAGE_RELEASE, projectId, null, dto.RequestId,
                new ProjectStorageReleaseParametersDto { ProjectId = projectId }, String.Format(ProjectStorageReleaseConst.EXCLUSIVE_KEY_FORMAT, projectId));
            AddAuditLog(AuditLogConstants.ACTION_PROJECT_STORAGE_RELEASE_START, AuditLogConstants.ACTION_TYPE_UPDATE,
                $"Bắt đầu giải phóng kho dự án {project.Name} (Id = {projectId}), tác vụ #{backgroundTaskId}", null,
                new { ProjectId = projectId, BackgroundTaskId = backgroundTaskId });
            await _unitOfWork.SaveChangesAsync();
            return new ViewStartProjectStorageReleaseDto { BackgroundTaskId = backgroundTaskId };
        }

        // Từng link đã ký chưa giải phóng: đọc lại ngay trước khi xoá, lấy dung lượng, xoá file gốc trên kho rồi đánh dấu văn bản cùng link.
        // Chạy lại an toàn: link đã đánh dấu bị bỏ, object đã mất thì xoá không lỗi. Xong mọi link thì dự án chuyển Lưu trữ
        public async Task<ProjectStorageReleaseResultDto> RunFromJob(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            var projectId = JsonSerializer.Deserialize<ProjectStorageReleaseParametersDto>(backgroundTask.ParametersJson)!.ProjectId;
            var userId = backgroundTask.CreatedByUserId;
            _logger.LogInformation($"{nameof(RunFromJob)}, taskId={backgroundTask.Id}, projectId={projectId}, attempt={backgroundTask.Attempt}");
            var project = await EnsureCanReleaseAsync(projectId, userId);

            var result = new ProjectStorageReleaseResultDto();
            var candidates = new List<(string FileUrl, string ObjectKey)>();
            foreach (var link in await _submissionRepository.GetStorageLinkStatesAsync(projectId))
            {
                var objectKey = _fileStorageExternal.TryGetObjectKey(link.FileUrl);
                switch (ProjectDomainService.ClassifyStorageLink(link, objectKey != null))
                {
                    case ProjectStorageReleaseConst.LINK_RELEASABLE:
                        candidates.Add((link.FileUrl, objectKey!));
                        break;
                    case ProjectStorageReleaseConst.LINK_EXTERNAL:
                        result.SkippedExternal++;
                        break;
                    case ProjectStorageReleaseConst.LINK_SHARED:
                        result.SkippedShared++;
                        break;
                    case ProjectStorageReleaseConst.LINK_UNSIGNED:
                        result.SkippedUnsigned++;
                        break;
                }
            }

            var processedCount = 0;
            foreach (var (fileUrl, objectKey) in candidates)
            {
                var link = await _submissionRepository.FindStorageLinkStateAsync(projectId, fileUrl);
                if (link == null || ProjectDomainService.ClassifyStorageLink(link, true) != ProjectStorageReleaseConst.LINK_RELEASABLE)
                {
                    result.SkippedShared++;
                }
                else
                {
                    result.ReleasedBytes += await _fileStorageExternal.TryGetSizeAsync(objectKey) ?? 0;
                    await _fileStorageExternal.DeleteAsync(objectKey);
                    await _submissionRepository.MarkSourceReleasedByFileUrlAsync(projectId, fileUrl, GetVietnamTime());
                    result.ReleasedFiles++;
                }
                processedCount++;
                if (processedCount % ProjectStorageReleaseConst.BATCH_SIZE == 0)
                {
                    await progress.ReportAsync(processedCount * BackgroundTaskConst.PROGRESS_DONE / candidates.Count,
                        String.Format(ProjectStorageReleaseConst.PROGRESS_FORMAT, result.ReleasedFiles, candidates.Count, result.SkippedShared));
                }
            }

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _projectRepository.LockAsync(projectId);
                await _projectRepository.ReloadAsync(project);
                var oldStatus = project.Status;
                project.Archive(userId, GetVietnamTime());
                _projectRepository.Update(project);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_STORAGE_RELEASE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Giải phóng kho dự án {project.Name}: {result.ReleasedFiles} file, {result.ReleasedBytes} byte",
                    new { ProjectId = projectId, Status = oldStatus },
                    new { ProjectId = projectId, project.Status, BackgroundTaskId = backgroundTask.Id, result.ReleasedFiles, result.ReleasedBytes,
                        result.SkippedExternal, result.SkippedShared, result.SkippedUnsigned }, userId);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(RunFromJob)}, taskId={backgroundTask.Id}, projectId={projectId}");
                await transaction.RollbackAsync();
                throw;
            }
            return result;
        }

        // Chỉ Admin, chỉ dự án Đã xong; tác vụ nền kiểm lại theo người tạo vì dự án có thể đổi trong lúc chờ
        private async Task<Project> EnsureCanReleaseAsync(int projectId, string userId)
        {
            ProjectDomainService.EnsureCanReleaseStorage(PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(userId)));
            var project = await _projectRepository.FindByIdAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.EnsureStorageReleasable();
            return project;
        }
    }
}
