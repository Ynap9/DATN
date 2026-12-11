using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sh.be.applications.Base;
using sh.be.applications.Base.Dtos.Ai;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Ai;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Module.Ai.Dtos.AiOcr;
using sh.be.applications.Module.Ai.Interfaces.Queries;
using sh.be.applications.Module.Ai.Interfaces.Services;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Ai.Budgets.Entities;
using sh.be.domain.Module.Ai.Budgets.Repositories;
using sh.be.domain.Module.Ai.Budgets.Services;
using sh.be.domain.Module.Ai.Models.Repositories;
using sh.be.domain.Module.Ai.Ocr.Services;
using sh.be.domain.Module.Ai.ProjectConfigs.Repositories;
using sh.be.domain.Module.Ai.ProjectConfigs.Services;
using sh.be.domain.Module.Ai.Prompts.Repositories;
using sh.be.domain.Module.Ai.Prompts.Services;
using sh.be.domain.Module.Ai.Providers.Repositories;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.DocumentFields.Repositories;
using sh.be.domain.Module.Construction.DocumentFields.Services;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.Assignments.Repositories;
using sh.be.shared.Constants.Ai;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Net;
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace sh.be.applications.Module.Ai.Implements
{
    public class AiOcrService : BaseService, IAiOcrService
    {
        private readonly ISubmissionRepository _submissionRepository;
        private readonly IProjectAiConfigRepository _projectAiConfigRepository;
        private readonly IAiModelRepository _aiModelRepository;
        private readonly IAiProviderRepository _aiProviderRepository;
        private readonly IPromptTemplateRepository _promptTemplateRepository;
        private readonly IPromptFieldConfigRepository _promptFieldConfigRepository;
        private readonly IDocumentFieldRepository _documentFieldRepository;
        private readonly DocumentFieldDomainService _documentFieldDomainService;
        private readonly ISecretProtectorExternal _secretProtectorExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly IAiOcrExternal _aiOcrExternal;
        private readonly IProjectAiBudgetRepository _projectAiBudgetRepository;
        private readonly IAiUsageLogRepository _aiUsageLogRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IAiOcrQuery _aiOcrQuery;
        private readonly IAiCallGateExternal _aiCallGateExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly AiOcrSettings _aiOcrSettings;

        public AiOcrService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<AiOcrService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISubmissionRepository submissionRepository, IProjectAiConfigRepository projectAiConfigRepository, IAiModelRepository aiModelRepository, IAiProviderRepository aiProviderRepository,
            IPromptTemplateRepository promptTemplateRepository, IPromptFieldConfigRepository promptFieldConfigRepository, IDocumentFieldRepository documentFieldRepository,
            DocumentFieldDomainService documentFieldDomainService, ISecretProtectorExternal secretProtectorExternal, IFileStorageExternal fileStorageExternal, IAiOcrExternal aiOcrExternal,
            IProjectAiBudgetRepository projectAiBudgetRepository, IAiUsageLogRepository aiUsageLogRepository, IProjectRepository projectRepository, IAssignmentRepository assignmentRepository, IRoleRepository roleRepository,
            IAiOcrQuery aiOcrQuery, IAiCallGateExternal aiCallGateExternal, IBackgroundTaskService backgroundTaskService, IServiceScopeFactory serviceScopeFactory,
            IOptions<AiOcrSettings> aiOcrSettings
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _submissionRepository = submissionRepository;
            _projectAiConfigRepository = projectAiConfigRepository;
            _aiModelRepository = aiModelRepository;
            _aiProviderRepository = aiProviderRepository;
            _promptTemplateRepository = promptTemplateRepository;
            _promptFieldConfigRepository = promptFieldConfigRepository;
            _documentFieldRepository = documentFieldRepository;
            _documentFieldDomainService = documentFieldDomainService;
            _secretProtectorExternal = secretProtectorExternal;
            _fileStorageExternal = fileStorageExternal;
            _aiOcrExternal = aiOcrExternal;
            _projectAiBudgetRepository = projectAiBudgetRepository;
            _aiUsageLogRepository = aiUsageLogRepository;
            _projectRepository = projectRepository;
            _assignmentRepository = assignmentRepository;
            _roleRepository = roleRepository;
            _aiOcrQuery = aiOcrQuery;
            _aiCallGateExternal = aiCallGateExternal;
            _backgroundTaskService = backgroundTaskService;
            _serviceScopeFactory = serviceScopeFactory;
            _aiOcrSettings = aiOcrSettings.Value;
        }

        // Đọc OCR một văn bản theo cấu hình AI của dự án: model chính, prompt đã xuất bản từng trường, link tạm của file trên kho; không ghi vào văn bản, chỉ ghi sổ token.
        // Đọc thử không đi qua bộ điều phối Redis: một lượt do người bấm, chạy được cả khi Redis tắt
        public async Task<AiOcrExtractResultDto> ExtractSubmission(int submissionId, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(ExtractSubmission)}, submissionId={submissionId}");
            var submission = await _submissionRepository.FindByIdAsync(submissionId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
            // File gốc đã giải phóng kho thì đọc bản ký
            var objectKey = (submission.SourceReleasedDate != null ? submission.GetSignedObjectKey() : _fileStorageExternal.TryGetObjectKey(submission.FileUrlS3Object))
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorSubmissionFileNotInStorage);
            if (await _projectAiConfigRepository.FindByProjectAndDocumentTypeAsync(submission.ProjectId, submission.DocumentTypeId) == null)
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorProjectConfigUnavailable);
            }
            var budget = await _projectAiBudgetRepository.FindByProjectAsync(submission.ProjectId);
            if (budget?.TokenLimit != null)
            {
                ProjectAiBudgetDomainService.EnsureNotExhausted(budget.TokenLimit, await _aiUsageLogRepository.SumTokensByProjectAsync(submission.ProjectId));
            }
            var plan = await BuildPlanAsync(submission.ProjectId, submission.DocumentTypeId);
            var request = BuildRequest(plan, submission.FileName, objectKey, $"{AiOcrConst.CORRELATION_PREFIX}{submissionId}");
            cancellationToken.ThrowIfCancellationRequested();
            AiOcrExtractResultDto result;
            try
            {
                // Đã gửi đi là chờ tới khi có kết quả, người dùng đóng trang cũng không huỷ: token đã tốn phải ghi được
                result = await _aiOcrExternal.ExtractAsync(request, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ExtractSubmission)}, submissionId={submissionId}");
                await SaveUsageAsync(submission.ProjectId, submission.DocumentTypeId, submissionId, plan.AiModelId, AiUsageConst.SOURCE_PREVIEW, new AiOcrExtractResultDto { ErrorCode = AiUsageConst.ERROR_SERVICE_UNAVAILABLE }, getCurrentUserId());
                throw;
            }
            await SaveUsageAsync(submission.ProjectId, submission.DocumentTypeId, submissionId, plan.AiModelId, AiUsageConst.SOURCE_PREVIEW, result, getCurrentUserId());
            return result;
        }

        // OCR cả dự án: kiểm dự án, hạn mức, bộ điều phối, loại tài liệu đọc được; có văn bản đã sửa mà chưa chọn cách xử lý thì trả số liệu để hỏi,
        // ngược lại đưa vào hàng đợi (chưa chọn mà không có văn bản đã sửa thì chạy chế độ bỏ qua, văn bản bị sửa trong lúc chờ vẫn được giữ)
        public async Task<ViewRunProjectAiOcrDto> RunProject(int projectId, RunProjectAiOcrDto dto)
        {
            _logger.LogInformation($"{nameof(RunProject)}, projectId={projectId}, requestId={dto.RequestId}, editedMode={dto.EditedMode}");
            var editedMode = AiOcrBatchDomainService.NormalizeEditedMode(dto.EditedMode);
            var project = await _projectRepository.FindByIdAsNoTrackingAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.EnsureAiOcrRunnable(await IsAdminAsync(getCurrentUserId()));
            var budget = await _projectAiBudgetRepository.FindByProjectAsync(projectId);
            ProjectAiBudgetDomainService.EnsureNotExhausted(budget?.TokenLimit, budget?.TokenLimit == null ? 0 : await _aiUsageLogRepository.SumTokensByProjectAsync(projectId));
            if (!_aiCallGateExternal.IsAvailable)
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorOcrCoordinatorUnavailable, AiOcrConst.COORDINATOR_UNAVAILABLE_RUN_MESSAGE);
            }

            var view = new ViewRunProjectAiOcrDto();
            var plans = new List<AiOcrBatchPlanDto>();
            foreach (var documentType in await _aiOcrQuery.GetProjectDocumentTypes(projectId))
            {
                var (plan, skipReason) = await TryBuildPlanAsync(projectId, documentType.DocumentTypeId);
                if (plan != null)
                {
                    plans.Add(plan);
                }
                view.DocumentTypes.Add(new ViewAiOcrDocumentTypeDto
                {
                    DocumentTypeId = documentType.DocumentTypeId,
                    DocumentTypeName = documentType.Name,
                    SkipReason = skipReason,
                });
            }
            if (plans.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorOcrNothingToRun, String.Format(AiOcrConst.NOTHING_TO_RUN_NO_TYPE_FORMAT,
                    String.Join(AiOcrConst.SKIP_REASON_SEPARATOR, view.DocumentTypes.Select(type => String.Format(AiOcrConst.SKIP_REASON_FORMAT, type.DocumentTypeName, type.SkipReason)))));
            }

            var candidates = await _aiOcrQuery.GetCandidates(projectId, plans.Select(plan => plan.DocumentTypeId).ToList(), plans.SelectMany(plan => plan.OcrFieldIds).ToList());
            foreach (var type in view.DocumentTypes.Where(type => type.SkipReason == null))
            {
                type.SubmissionCount = candidates.Count(candidate => candidate.DocumentTypeId == type.DocumentTypeId && !candidate.IsSigned);
                type.EditedCount = candidates.Count(candidate => candidate.DocumentTypeId == type.DocumentTypeId && !candidate.IsSigned && candidate.IsEdited);
            }
            view.SubmissionCount = view.DocumentTypes.Sum(type => type.SubmissionCount);
            view.EditedCount = view.DocumentTypes.Sum(type => type.EditedCount);
            view.SignedCount = candidates.Count(candidate => candidate.IsSigned);
            if (editedMode == null && view.EditedCount > 0)
            {
                view.NeedsConfirmation = true;
                return view;
            }
            editedMode ??= AiOcrConst.EDITED_MODE_SKIP;
            if (view.SubmissionCount == 0 || (editedMode == AiOcrConst.EDITED_MODE_SKIP && view.SubmissionCount == view.EditedCount))
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorOcrNothingToRun, AiOcrConst.NOTHING_TO_RUN_NO_SUBMISSION);
            }

            view.EditedMode = editedMode;
            view.BackgroundTaskId = await _backgroundTaskService.EnqueueAsync(BackgroundTaskConst.KIND_AI_OCR_PROJECT, projectId, null, dto.RequestId,
                new AiOcrProjectParametersDto { EditedMode = editedMode }, String.Format(AiOcrConst.EXCLUSIVE_KEY_FORMAT, projectId));
            AddAuditLog(AuditLogConstants.ACTION_AI_OCR_PROJECT_RUN, AuditLogConstants.ACTION_TYPE_CREATE,
                $"Chạy OCR cả dự án {project.Name} (Id = {projectId}), tác vụ #{view.BackgroundTaskId}", null,
                new { ProjectId = projectId, view.BackgroundTaskId, EditedMode = editedMode, view.SubmissionCount, view.EditedCount });
            await _unitOfWork.SaveChangesAsync();
            return view;
        }

        // Điều phối tác vụ OCR cả dự án: lần lượt từng loại tài liệu, mỗi loại tối đa ParallelLimit văn bản cùng lúc, mỗi văn bản xin chỗ ở Redis trước khi gửi sh.ai.
        // Văn bản đã xử lý ở lần chạy trước của cùng tác vụ (sổ token nguồn BATCH từ lúc tạo tác vụ) không đọc lại.
        // Lỗi tạm thời (Redis, sh.ai, model) hoặc lỗi hệ thống: thôi phát văn bản mới, chờ văn bản đang đọc ghi xong rồi mới ném để khung tác vụ hẹn chạy lại
        public async Task<AiOcrProjectResultDto> RunProjectFromJob(BackgroundTask backgroundTask, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(RunProjectFromJob)}, taskId={backgroundTask.Id}, projectId={backgroundTask.ProjectId}, attempt={backgroundTask.Attempt}");
            var projectId = backgroundTask.ProjectId!.Value;
            var editedMode = JsonSerializer.Deserialize<AiOcrProjectParametersDto>(backgroundTask.ParametersJson)!.EditedMode;
            var userId = backgroundTask.CreatedByUserId;
            var project = await _projectRepository.FindByIdAsNoTrackingAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.EnsureAiOcrRunnable(await IsAdminAsync(userId));

            var result = new AiOcrProjectResultDto();
            var plans = new List<AiOcrBatchPlanDto>();
            foreach (var documentType in await _aiOcrQuery.GetProjectDocumentTypes(projectId))
            {
                var (plan, skipReason) = await TryBuildPlanAsync(projectId, documentType.DocumentTypeId);
                if (plan != null)
                {
                    plans.Add(plan);
                }
                else
                {
                    result.SkippedDocumentTypes.Add(String.Format(AiOcrConst.SKIP_REASON_FORMAT, documentType.Name, skipReason));
                }
            }
            if (plans.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorOcrNothingToRun,
                    String.Format(AiOcrConst.NOTHING_TO_RUN_NO_TYPE_FORMAT, String.Join(AiOcrConst.SKIP_REASON_SEPARATOR, result.SkippedDocumentTypes)));
            }

            var handledSubmissionIds = await _aiUsageLogRepository.GetBatchHandledSubmissionIdsAsync(projectId, backgroundTask.CreatedDate, AiUsageConst.RETRY_ERROR_CODES);
            var candidates = (await _aiOcrQuery.GetCandidates(projectId, plans.Select(plan => plan.DocumentTypeId).ToList(), plans.SelectMany(plan => plan.OcrFieldIds).ToList()))
                .Where(candidate => !candidate.IsSigned && (editedMode == AiOcrConst.EDITED_MODE_OVERWRITE || !candidate.IsEdited))
                .ToList();
            result.AlreadyHandled = candidates.Count(candidate => handledSubmissionIds.Contains(candidate.SubmissionId));
            candidates = candidates.Where(candidate => !handledSubmissionIds.Contains(candidate.SubmissionId)).ToList();
            result.Total = candidates.Count + result.AlreadyHandled;

            var tokenLimit = (await _projectAiBudgetRepository.FindByProjectAsync(projectId))?.TokenLimit;
            // Token đã dùng theo sổ SQL, cộng thêm token văn bản của lần chạy này vừa ghi; đọc lại SQL định kỳ để tính cả lượt đọc thử của người khác
            long usedTokens = 0;
            var usedTokensReadDate = DateTime.MinValue;
            var processedCount = result.AlreadyHandled;
            Exception? stopError = null;
            var isBudgetExhausted = false;
            var inFlight = new List<Task<AiOcrSubmissionOutcomeDto>>();
            await progress.ReportAsync(PercentOf(processedCount, result.Total), FormatProgress());

            foreach (var plan in plans)
            {
                foreach (var candidate in candidates.Where(candidate => candidate.DocumentTypeId == plan.DocumentTypeId))
                {
                    while (inFlight.Count >= plan.ParallelLimit && stopError == null)
                    {
                        await CollectAsync(AiOcrConst.HEARTBEAT_SECONDS * 1000, null);
                    }

                    AiCallLeaseDto? lease = null;
                    while (lease == null && stopError == null && !isBudgetExhausted)
                    {
                        long? budgetCapacity = null;
                        if (tokenLimit != null)
                        {
                            if (GetVietnamTime() - usedTokensReadDate > TimeSpan.FromSeconds(AiOcrConst.HEARTBEAT_SECONDS))
                            {
                                usedTokens = await _aiUsageLogRepository.SumTokensByProjectAsync(projectId);
                                usedTokensReadDate = GetVietnamTime();
                            }
                            if (ProjectAiBudgetDomainService.IsExhausted(tokenLimit, usedTokens))
                            {
                                isBudgetExhausted = true;
                                break;
                            }
                            budgetCapacity = tokenLimit.Value - usedTokens;
                        }
                        try
                        {
                            var gate = await _aiCallGateExternal.TryAcquireAsync(new AiCallGateRequestDto
                            {
                                Owner = $"{backgroundTask.Id}:{candidate.SubmissionId}",
                                ProviderId = plan.ProviderId,
                                SlotCount = plan.SlotCount,
                                SlotCapacity = plan.ProviderMaxConcurrency,
                                CallCount = plan.Fields.Count,
                                CallsPerMinute = plan.ProviderRateLimitPerMinute,
                                ProjectId = projectId,
                                BudgetTokens = plan.EstimatedTokens,
                                BudgetCapacity = budgetCapacity,
                                LeaseSeconds = _aiOcrSettings.TimeoutSeconds + AiOcrConst.LEASE_MARGIN_SECONDS,
                            });
                            if (gate.Lease != null)
                            {
                                lease = gate.Lease;
                                break;
                            }
                            // Hết chỗ là chờ (khác Redis sập): vừa chờ vừa nhận văn bản đang đọc xong và báo nhịp sống cho watchdog
                            await CollectAsync(Math.Clamp(gate.WaitMilliseconds, AiOcrConst.GATE_POLL_MIN_MILLISECONDS, AiOcrConst.GATE_POLL_MAX_MILLISECONDS), gate.Status switch
                            {
                                AiOcrConst.GATE_WAIT_RATE => AiOcrConst.WAIT_REASON_RATE,
                                AiOcrConst.GATE_WAIT_BUDGET => AiOcrConst.WAIT_REASON_BUDGET,
                                _ => AiOcrConst.WAIT_REASON_SLOT,
                            });
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, $"{nameof(RunProjectFromJob)}, taskId={backgroundTask.Id}, acquire failed");
                            stopError ??= ex;
                        }
                    }
                    if (lease == null)
                    {
                        break;
                    }
                    inFlight.Add(ProcessInScopeAsync(plan, candidate.SubmissionId, lease));
                }
                while (inFlight.Count > 0)
                {
                    await CollectAsync(AiOcrConst.HEARTBEAT_SECONDS * 1000, null);
                }
                if (stopError != null || isBudgetExhausted)
                {
                    break;
                }
            }

            if (stopError != null)
            {
                ExceptionDispatchInfo.Throw(stopError);
            }
            if (isBudgetExhausted)
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorProjectBudgetExhausted, String.Format(AiOcrConst.BUDGET_STOPPED_FORMAT, processedCount, result.Total));
            }
            await progress.ReportAsync(BackgroundTaskConst.PROGRESS_DONE, FormatProgress());
            return result;

            // Chờ một văn bản đang đọc xong hoặc hết thời gian chờ; gom kết quả văn bản đã xong rồi báo tiến độ (chỉ luồng điều phối gọi, tuần tự)
            async Task CollectAsync(int waitMilliseconds, string? waitReason)
            {
                var delay = Task.Delay(waitMilliseconds);
                await (inFlight.Count > 0 ? Task.WhenAny(Task.WhenAny(inFlight), delay) : delay);
                foreach (var task in inFlight.Where(task => task.IsCompleted).ToList())
                {
                    inFlight.Remove(task);
                    try
                    {
                        var outcome = await task;
                        processedCount++;
                        usedTokens += outcome.Tokens;
                        result.Tokens += outcome.Tokens;
                        result.ChangedFieldCount += outcome.ChangedFieldCount;
                        switch (outcome.Kind)
                        {
                            case AiOcrConst.OUTCOME_WRITTEN: result.Written++; break;
                            case AiOcrConst.OUTCOME_UNCHANGED: result.Unchanged++; break;
                            case AiOcrConst.OUTCOME_SKIPPED_EDITED: result.SkippedEdited++; break;
                            case AiOcrConst.OUTCOME_FAILED: result.Failed++; break;
                            default: result.Skipped++; break;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, $"{nameof(RunProjectFromJob)}, taskId={backgroundTask.Id}, submission failed");
                        stopError ??= ex;
                    }
                }
                await progress.ReportAsync(PercentOf(processedCount, result.Total), waitReason == null ? FormatProgress()
                    : String.Format(AiOcrConst.PROGRESS_WAITING_FORMAT, processedCount, result.Total, waitReason));
            }

            // Mỗi văn bản một DI scope: DbContext không dùng chung được giữa các luồng
            async Task<AiOcrSubmissionOutcomeDto> ProcessInScopeAsync(AiOcrBatchPlanDto plan, int submissionId, AiCallLeaseDto lease)
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                return await scope.ServiceProvider.GetRequiredService<IAiOcrService>()
                    .ProcessSubmissionInBatch(plan, submissionId, editedMode, backgroundTask.Id, userId, lease);
            }

            string FormatProgress()
            {
                return String.Format(AiOcrConst.PROGRESS_FORMAT, processedCount, result.Total, result.Written, result.Unchanged + result.SkippedEdited + result.Skipped, result.Failed);
            }

            static int PercentOf(int done, int total)
            {
                return total == 0 ? BackgroundTaskConst.PROGRESS_DONE : done * BackgroundTaskConst.PROGRESS_DONE / total;
            }
        }

        // Đọc và ghi một văn bản của lô với chỗ đã giữ ở Redis: nhả chỗ gọi model ngay khi sh.ai trả, nhả token giữ chỗ sau khi sổ token đã lưu.
        // Ghi dữ liệu và sổ token cùng một transaction: sổ thành công có nghĩa là dữ liệu đã ghi, nên chạy lại tác vụ bỏ qua đúng văn bản đã xong
        public async Task<AiOcrSubmissionOutcomeDto> ProcessSubmissionInBatch(AiOcrBatchPlanDto plan, int submissionId, string editedMode, int backgroundTaskId, string userId,
            AiCallLeaseDto lease)
        {
            var isCallsReleased = false;
            try
            {
                // Đọc không theo dõi (AsNoTracking): lần đọc có khoá trong transaction ghi phải lấy giá trị mới từ DB, không lấy bản đã nạp vào DbContext
                var submission = await _aiOcrQuery.FindBatchSubmission(submissionId, plan.OcrFieldIds.ToList());
                var objectKey = submission == null || submission.IsSigned ? null : _fileStorageExternal.TryGetObjectKey(submission.FileUrlS3Object);
                if (submission == null || objectKey == null)
                {
                    return new AiOcrSubmissionOutcomeDto { Kind = AiOcrConst.OUTCOME_SKIPPED };
                }
                // Bỏ qua văn bản đã sửa: xét lại trước khi gửi (danh sách dựng lúc bắt đầu có thể đã cũ) để không tốn token cho văn bản sẽ không ghi
                if (editedMode == AiOcrConst.EDITED_MODE_SKIP && submission.IsEdited)
                {
                    return new AiOcrSubmissionOutcomeDto { Kind = AiOcrConst.OUTCOME_SKIPPED_EDITED };
                }

                var request = BuildRequest(plan, submission.FileName, objectKey, String.Format(AiOcrConst.BATCH_CORRELATION_FORMAT, backgroundTaskId, submissionId));
                AiOcrExtractResultDto result;
                try
                {
                    result = await _aiOcrExternal.ExtractAsync(request, CancellationToken.None);
                }
                catch (Exception)
                {
                    await _aiCallGateExternal.ReleaseCallsAsync(lease, 0);
                    isCallsReleased = true;
                    await SaveUsageAsync(plan.ProjectId, plan.DocumentTypeId, submissionId, plan.AiModelId, AiUsageConst.SOURCE_BATCH, new AiOcrExtractResultDto { ErrorCode = AiUsageConst.ERROR_SERVICE_UNAVAILABLE }, userId);
                    throw;
                }
                await _aiCallGateExternal.ReleaseCallsAsync(lease, result.Attempts);
                isCallsReleased = true;
                var tokens = (long)result.Tokens.Input + result.Tokens.Output;
                if (!result.Ok)
                {
                    await SaveUsageAsync(plan.ProjectId, plan.DocumentTypeId, submissionId, plan.AiModelId, AiUsageConst.SOURCE_BATCH, result, userId);
                    // Lỗi model / mạng có thể tự khỏi: dừng cả lô để thử lại sau, không đọc tiếp cho cùng hỏng; lỗi của riêng văn bản thì giữ nguyên văn bản, đọc tiếp
                    if (result.Retryable)
                    {
                        throw new UserFriendlyException(ErrorCodes.AiErrorOcrModelUnavailable, new HttpRequestException(result.ErrorMessage, null, HttpStatusCode.ServiceUnavailable));
                    }
                    return new AiOcrSubmissionOutcomeDto { Kind = AiOcrConst.OUTCOME_FAILED, Tokens = tokens };
                }

                // Model trả rỗng cho trường nào thì giữ giá trị cũ của trường đó
                var valuesByFieldId = result.Values
                    .Where(value => plan.DocumentFieldIdByKey.ContainsKey(value.Key) && !String.IsNullOrWhiteSpace(value.Value))
                    .GroupBy(value => plan.DocumentFieldIdByKey[value.Key])
                    .ToDictionary(group => group.Key, group => group.First().Value);
                for (var attempt = 1; ; attempt++)
                {
                    await using var transaction = await _unitOfWork.BeginTransactionAsync();
                    try
                    {
                        // Khoá cặp trước rồi mới khoá văn bản, cùng chiều Kiểm tra / import; import đang giữ khoá cặp thì chờ nó xong rồi ghi
                        await _submissionRepository.LockImportAsync(plan.ProjectId, plan.DocumentTypeId);
                    }
                    catch (UserFriendlyException ex) when (ex.ErrorCode == ErrorCodes.ConstructionErrorImportInProgress && attempt < AiOcrConst.WRITE_LOCK_ATTEMPTS)
                    {
                        await transaction.RollbackAsync();
                        continue;
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        await SaveWriteFailedUsageAsync(plan, submissionId, result, userId, ex);
                        throw;
                    }

                    try
                    {
                        (await _projectRepository.FindByIdAsNoTrackingAsync(plan.ProjectId)
                            ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound)).EnsureAiOcrRunnable(await IsAdminAsync(userId));
                        var lockedSubmission = await _submissionRepository.FindByIdForUpdateAsync(submissionId);
                        var outcome = new AiOcrSubmissionOutcomeDto { Kind = AiOcrConst.OUTCOME_SKIPPED, Tokens = tokens };
                        if (lockedSubmission != null && lockedSubmission.SignedDate == null)
                        {
                            var datas = await _submissionRepository.GetDatasBySubmissionIdAsync(submissionId);
                            var hasDataHolder = await _assignmentRepository.FindHolderAsync(submissionId, RoleConstants.ROLE_DATA) != null;
                            // Chế độ bỏ qua: xét lại ngay trước khi ghi, dưới khoá văn bản, vì người nhập có thể vừa sửa trong lúc model đang đọc
                            if (editedMode == AiOcrConst.EDITED_MODE_SKIP && AiOcrBatchDomainService.IsEdited(lockedSubmission.StatusCheck, hasDataHolder, datas, plan.OcrFieldIds))
                            {
                                outcome.Kind = AiOcrConst.OUTCOME_SKIPPED_EDITED;
                            }
                            else
                            {
                                var now = GetVietnamTime();
                                var writePlan = AiOcrBatchDomainService.BuildWritePlan(lockedSubmission, valuesByFieldId, datas, plan.OrderFieldImportByFieldId, userId, now);
                                _submissionRepository.AddDatas(writePlan.DatasToInsert);
                                if (writePlan.Changes.Count > 0)
                                {
                                    lockedSubmission.MarkDataModified(userId, now);
                                }
                                var overwrittenChanges = writePlan.OverwrittenChanges;
                                if (overwrittenChanges.Count > 0)
                                {
                                    AddAuditLog(AuditLogConstants.ACTION_AI_OCR_OVERWRITE, AuditLogConstants.ACTION_TYPE_UPDATE,
                                        $"OCR cả dự án (tác vụ #{backgroundTaskId}) ghi đè {overwrittenChanges.Count} trường của văn bản {lockedSubmission.FileName} (Id = {submissionId})",
                                        overwrittenChanges.Select(change => new { change.DocumentFieldId, Data = change.OldData }),
                                        overwrittenChanges.Select(change => new { change.DocumentFieldId, Data = change.NewData }), userId);
                                }
                                outcome.Kind = writePlan.Changes.Count > 0 ? AiOcrConst.OUTCOME_WRITTEN : AiOcrConst.OUTCOME_UNCHANGED;
                                outcome.ChangedFieldCount = writePlan.Changes.Count;
                            }
                        }
                        _aiUsageLogRepository.Add(CreateUsageLog(plan.ProjectId, plan.DocumentTypeId, submissionId, plan.AiModelId, AiUsageConst.SOURCE_BATCH, result, userId));
                        await _unitOfWork.SaveChangesAsync();
                        await transaction.CommitAsync();
                        return outcome;
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        await SaveWriteFailedUsageAsync(plan, submissionId, result, userId, ex);
                        throw;
                    }
                }
            }
            finally
            {
                if (!isCallsReleased)
                {
                    await _aiCallGateExternal.ReleaseCallsAsync(lease, 0);
                }
                await _aiCallGateExternal.ReleaseBudgetAsync(lease);
            }
        }

        // Dựng kế hoạch đọc của cặp; cặp không dùng được thì trả lý do bỏ qua thay vì ném
        private async Task<(AiOcrBatchPlanDto? Plan, string? SkipReason)> TryBuildPlanAsync(int projectId, int documentTypeId)
        {
            try
            {
                return (await BuildPlanAsync(projectId, documentTypeId), null);
            }
            catch (UserFriendlyException ex)
            {
                return (null, ex.ErrorCode == ErrorCodes.AiErrorPromptTemplateNotFound ? AiOcrConst.SKIP_REASON_NO_PROMPT : ex.Message);
            }
        }

        // Cấu hình AI của cặp → model, nhà cung cấp, key, prompt từng trường (chỉ trường của cặp trong dự án), luật trang, số chỗ gọi model, token ước tính
        private async Task<AiOcrBatchPlanDto> BuildPlanAsync(int projectId, int documentTypeId)
        {
            // Đọc thử đã chặn cặp chưa cấu hình trước khi gọi tới đây, nên câu này chỉ hiện làm lý do bỏ qua loại tài liệu của OCR cả dự án
            var config = await _projectAiConfigRepository.FindByProjectAndDocumentTypeAsync(projectId, documentTypeId)
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorProjectConfigUnavailable, AiOcrConst.SKIP_REASON_NO_CONFIG);
            var aiModel = await _aiModelRepository.FindByIdAsync(config.PrimaryModelId);
            var (model, provider) = ProjectAiConfigDomainService.ResolveUsable(config.AiMode, aiModel, aiModel == null ? null : await _aiProviderRepository.FindByIdAsync(aiModel.ProviderId));
            var pageRule = ProjectAiConfigDomainService.ParsePageRule(config.PageRuleJson);
            var template = (config.PromptTemplateId.HasValue
                    ? await _promptTemplateRepository.FindByIdAsync(config.PromptTemplateId.Value)
                    : await _promptTemplateRepository.FindPublishedAsync(documentTypeId))
                ?? throw new UserFriendlyException(ErrorCodes.AiErrorPromptTemplateNotFound);
            var mappings = await _projectRepository.GetDocumentFieldsAsync(projectId, documentTypeId);
            var orderFieldImportByFieldId = mappings.GroupBy(mapping => mapping.DocumentFieldId).ToDictionary(group => group.Key, group => group.First().OrderFieldImport);
            var documentFields = (await _documentFieldRepository.GetByDocumentTypeIdAsync(template.DocumentTypeId))
                .Where(field => orderFieldImportByFieldId.ContainsKey(field.Id))
                .ToList();
            var fieldConfigs = await _promptFieldConfigRepository.GetByTemplateIdAsync(template.Id);
            var prompt = PromptTemplateDomainService.ComposePerField(template, fieldConfigs, documentFields,
                await _documentFieldDomainService.GetEnumFieldValuesAsync(template.DocumentTypeId), config.ExtraInstruction);
            if (prompt.Fields.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.AiErrorProjectConfigUnavailable, AiOcrConst.SKIP_REASON_NO_FIELD);
            }
            var apiKey = provider.HasApiKey
                ? _secretProtectorExternal.TryUnprotect(provider.GetApiKeyEncrypted(), AiProviderConst.API_KEY_PROTECTOR_PURPOSE)
                    ?? throw new UserFriendlyException(ErrorCodes.AiErrorProviderApiKeyUnreadable)
                : null;
            var fieldConcurrency = AiOcrBatchDomainService.ResolveFieldConcurrency(_aiOcrSettings.FieldConcurrency, provider.MaxConcurrency);
            var outputKeys = prompt.Fields.Select(field => field.OutputKey).ToHashSet(StringComparer.OrdinalIgnoreCase);

            var plan = new AiOcrBatchPlanDto
            {
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                AiModelId = model.Id,
                ProviderId = provider.Id,
                ProviderMaxConcurrency = provider.MaxConcurrency,
                ProviderRateLimitPerMinute = provider.RateLimitPerMinute,
                ParallelLimit = Math.Max(1, config.ParallelLimit),
                FieldConcurrency = fieldConcurrency,
                SlotCount = AiOcrBatchDomainService.ResolveSlotCount(prompt.Fields.Count, fieldConcurrency),
                EstimatedTokens = AiOcrBatchDomainService.EstimateTokens(await _aiUsageLogRepository.GetAverageSuccessTokensAsync(projectId, documentTypeId), prompt.Fields.Count),
                Model = new AiOcrModelDto
                {
                    BaseUrl = provider.BaseUrl,
                    RemoteName = model.RemoteModelName,
                    ApiKey = apiKey,
                    Headers = String.IsNullOrEmpty(provider.ExtraHeadersJson) ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(provider.ExtraHeadersJson),
                    TimeoutSeconds = provider.TimeoutSeconds,
                    Params = ProjectAiConfigDomainService.MergeParams(model, config).ToDictionary(item => item.Key, item => (object)item.Value),
                },
                Pages = new AiOcrPagesDto
                {
                    First = pageRule.First,
                    Last = pageRule.Last,
                    Ranges = pageRule.Ranges,
                    Max = pageRule.SkipOver,
                    Overflow = pageRule.SkipOver.HasValue ? AiOcrConst.OVERFLOW_SKIP : null,
                },
                SystemPrompt = prompt.SystemPrompt,
                Fields = prompt.Fields.Select(field => new AiOcrFieldDto
                {
                    Key = field.OutputKey,
                    Required = field.IsRequired,
                    Prompt = field.Prompt,
                    Scope = pageRule.Fields?.GetValueOrDefault(field.OutputKey) ?? AiOcrConst.SCOPE_ALL,
                }).ToList(),
                OrderFieldImportByFieldId = orderFieldImportByFieldId,
                OcrFieldIds = documentFields.Where(field => field.IsFieldOcr).Select(field => field.Id).ToHashSet(),
            };
            foreach (var fieldConfig in fieldConfigs.Where(fieldConfig => outputKeys.Contains(fieldConfig.OutputKey)))
            {
                plan.DocumentFieldIdByKey[fieldConfig.OutputKey] = fieldConfig.DocumentFieldId;
            }
            return plan;
        }

        // Request gửi sh.ai cho một văn bản theo kế hoạch của cặp, link file tạm 30 phút
        private AiOcrExtractRequestDto BuildRequest(AiOcrBatchPlanDto plan, string fileName, string objectKey, string correlationId)
        {
            return new AiOcrExtractRequestDto
            {
                CorrelationId = correlationId,
                File = new AiOcrFileDto
                {
                    Url = _fileStorageExternal.GetTemporaryUrl(objectKey, fileName, TimeSpan.FromMinutes(AiOcrConst.FILE_URL_MINUTES)),
                },
                Pages = plan.Pages,
                Model = plan.Model,
                Prompt = new AiOcrPromptDto
                {
                    Mode = AiOcrConst.MODE_PER_FIELD,
                    System = plan.SystemPrompt,
                    Fields = plan.Fields,
                    FieldConcurrency = plan.FieldConcurrency,
                },
                Output = new AiOcrOutputDto { Mode = AiOcrConst.OUTPUT_FREE },
            };
        }

        // Ghi một dòng sổ token
        private async Task SaveUsageAsync(int projectId, int documentTypeId, int submissionId, int aiModelId, string source, AiOcrExtractResultDto result, string userId)
        {
            _aiUsageLogRepository.Add(CreateUsageLog(projectId, documentTypeId, submissionId, aiModelId, source, result, userId));
            await _unitOfWork.SaveChangesAsync();
        }

        private AiUsageLog CreateUsageLog(int projectId, int documentTypeId, int submissionId, int aiModelId, string source, AiOcrExtractResultDto result, string userId)
        {
            return AiUsageLog.Create(projectId, documentTypeId, submissionId, aiModelId, source,
                result.Tokens.Input, result.Tokens.Output, result.Attempts, result.ElapsedMs, result.Ok, result.ErrorCode, userId, GetVietnamTime());
        }

        // Người thao tác có vai Admin / SuperAdmin không: dự án Lưu trữ chỉ Admin được chạy OCR
        private async Task<bool> IsAdminAsync(string userId)
        {
            return PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(userId));
        }

        // Ghi dữ liệu lỗi sau khi model đã đọc: vẫn ghi token đã tốn, mã WRITE_FAILED để lần chạy lại đọc lại văn bản này.
        // Dùng scope mới vì DbContext hiện tại còn giữ các dòng dữ liệu chưa lưu được
        private async Task SaveWriteFailedUsageAsync(AiOcrBatchPlanDto plan, int submissionId, AiOcrExtractResultDto result, string userId, Exception writeException)
        {
            _logger.LogError(writeException, $"{nameof(ProcessSubmissionInBatch)}, submissionId={submissionId}, write failed");
            try
            {
                await using var scope = _serviceScopeFactory.CreateAsyncScope();
                scope.ServiceProvider.GetRequiredService<IAiUsageLogRepository>().Add(AiUsageLog.Create(plan.ProjectId, plan.DocumentTypeId, submissionId, plan.AiModelId,
                    AiUsageConst.SOURCE_BATCH, result.Tokens.Input, result.Tokens.Output, result.Attempts, result.ElapsedMs, false, AiUsageConst.ERROR_WRITE_FAILED, userId, GetVietnamTime()));
                await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(SaveWriteFailedUsageAsync)}, submissionId={submissionId}");
            }
        }
    }
}
