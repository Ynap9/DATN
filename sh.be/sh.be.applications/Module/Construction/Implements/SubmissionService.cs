using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Dtos.DataReader;
using sh.be.applications.Base.Interfaces.External.DataReader;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Construction.Dtos.QaAssignment;
using sh.be.applications.Module.Construction.Dtos.Submission;
using sh.be.applications.Module.Construction.Interfaces.Queries;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Base.Models;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.DocumentFields.Services;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.domain.Module.Core.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.BackgroundJob;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Construction.Implements
{
    public class SubmissionService : BaseService, ISubmissionService
    {
        private readonly ISubmissionQuery _submissionQuery;
        private readonly IProjectQuery _projectQuery;
        private readonly ISubmissionRepository _submissionRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IUserRepository _userRepository;
        private readonly SubmissionDomainService _submissionDomainService;
        private readonly QaAssignmentDomainService _qaAssignmentDomainService;
        private readonly DocumentFieldDomainService _documentFieldDomainService;
        private readonly ProjectDomainService _projectDomainService;
        private readonly IDataReaderExternal _dataReaderExternal;
        private readonly IExcelReaderExternal _excelReaderExternal;
        private readonly IExcelExternal _excelExternal;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ISubmissionAssignmentService _submissionAssignmentService;
        private readonly IProjectConfigService _projectConfigService;
        private readonly IGoogleSheetExternal _googleSheetExternal;
        private readonly IBackgroundTaskService _backgroundTaskService;
        private readonly IBackgroundTaskRepository _backgroundTaskRepository;
        private readonly INotificationService _notificationService;

        public SubmissionService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<SubmissionService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISubmissionQuery submissionQuery, IProjectQuery projectQuery, ISubmissionRepository submissionRepository, IRoleRepository roleRepository, IUserRepository userRepository,
            SubmissionDomainService submissionDomainService, QaAssignmentDomainService qaAssignmentDomainService, ProjectDomainService projectDomainService,
            IDataReaderExternal dataReaderExternal, IExcelReaderExternal excelReaderExternal, IExcelExternal excelExternal,
            IFileStorageExternal fileStorageExternal, ISubmissionAssignmentService submissionAssignmentService, IProjectConfigService projectConfigService,
            IGoogleSheetExternal googleSheetExternal, DocumentFieldDomainService documentFieldDomainService, IBackgroundTaskService backgroundTaskService,
            IBackgroundTaskRepository backgroundTaskRepository, INotificationService notificationService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider, roleRepository, projectDomainService)
        {
            _submissionQuery = submissionQuery;
            _projectQuery = projectQuery;
            _submissionRepository = submissionRepository;
            _roleRepository = roleRepository;
            _userRepository = userRepository;
            _submissionDomainService = submissionDomainService;
            _qaAssignmentDomainService = qaAssignmentDomainService;
            _documentFieldDomainService = documentFieldDomainService;
            _projectDomainService = projectDomainService;
            _dataReaderExternal = dataReaderExternal;
            _excelReaderExternal = excelReaderExternal;
            _excelExternal = excelExternal;
            _fileStorageExternal = fileStorageExternal;
            _submissionAssignmentService = submissionAssignmentService;
            _projectConfigService = projectConfigService;
            _googleSheetExternal = googleSheetExternal;
            _backgroundTaskService = backgroundTaskService;
            _backgroundTaskRepository = backgroundTaskRepository;
            _notificationService = notificationService;
        }

        // Import đang chạy trong tác vụ nền: id tác vụ để chốt Thành công trước Commit, và nơi báo tiến độ
        private record ImportTaskContext(int BackgroundTaskId, IBackgroundTaskProgress Progress);

        // Chạy thử import nối thêm hồ sơ mới từ link Google Sheet gửi lên, không ghi DB
        public async Task<ViewVerifyImportAppendSubmissionDto> VerifyImportAppend(ImportSheetSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(VerifyImportAppend)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            return await VerifyAppendAsync(dto, _ => ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
        }

        // Import nối thêm hồ sơ mới từ link Google Sheet gửi lên
        public async Task<ViewImportSubmissionResultDto> ImportAppend(ImportSheetSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(ImportAppend)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            var source = await LoadAppendSheetAsync(dto, await IsAdminAsync(getCurrentUserId()), _ => ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
            return await ImportAppendAsync(dto, source, getCurrentUserId(), ToGoogleAuditSource(dto.Url, dto.SheetName), null);
        }

        // Chạy thử import điền ô còn trống từ link Google Sheet gửi lên, không ghi DB
        public async Task<ViewVerifyImportBlankSubmissionDto> VerifyImportBlank(ImportSheetSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(VerifyImportBlank)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            return await VerifyBlankAsync(dto, _ => ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
        }

        // Import điền ô còn trống của hồ sơ đã có từ link Google Sheet gửi lên
        public async Task<ViewImportSubmissionResultDto> ImportBlank(ImportSheetSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(ImportBlank)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            var source = await LoadProjectSheetAsync(dto, await IsAdminAsync(getCurrentUserId()), null, null, _ => ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
            return await ImportBlankAsync(dto, source, getCurrentUserId(), ToGoogleAuditSource(dto.Url, dto.SheetName), null);
        }

        // Chạy thử import ghi đè một trường từ sheet chỉ định, không ghi DB
        public async Task<ViewVerifyImportOverwriteSubmissionDto> VerifyImportOverwrite(ImportOverwriteSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(VerifyImportOverwrite)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            return await VerifyOverwriteAsync(dto, ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
        }

        // Import ghi đè một trường của hồ sơ đã có từ sheet chỉ định
        public async Task<ViewImportSubmissionResultDto> ImportOverwrite(ImportOverwriteSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(ImportOverwrite)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            var source = await LoadOverwriteSheetAsync(dto, await IsAdminAsync(getCurrentUserId()), ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
            return await ImportOverwriteAsync(dto, source, getCurrentUserId(), ToGoogleAuditSource(dto.Url, dto.SheetName), null);
        }

        // Lấy danh sách sheet và header dòng 1 của link Google Sheet để người dùng chọn sheet khi import
        public async Task<List<SheetHeaderDto>> GetImportSheetHeaders(GetImportSheetHeadersDto dto)
        {
            _logger.LogInformation($"{nameof(GetImportSheetHeaders)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await _submissionDomainService.EnsureImportableProjectAsync(dto.ProjectId, await IsAdminAsync(getCurrentUserId()));
            await _submissionDomainService.EnsureDocumentTypeInProjectAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            return await _dataReaderExternal.GetSheetHeadersAsync(dto.Url);
        }

        // Gợi ý cột sheet cho từng trường của cặp dự án + loại văn bản theo tên cột đang lưu, không ghi DB
        public async Task<List<ViewImportFieldMappingDto>> MatchImportFieldMapping(MatchImportFieldMappingDto dto)
        {
            _logger.LogInformation($"{nameof(MatchImportFieldMapping)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await _submissionDomainService.EnsureImportableProjectAsync(dto.ProjectId, await IsAdminAsync(getCurrentUserId()));
            await _submissionDomainService.EnsureDocumentTypeInProjectAsync(dto.ProjectId, dto.DocumentTypeId);
            var mappings = await _submissionDomainService.GetImportMappingsAsync(dto.ProjectId, dto.DocumentTypeId);
            var fields = await _submissionDomainService.GetDocumentFieldsAsync(dto.DocumentTypeId);
            var headers = SubmissionImportDomainService.ApplyStartColumn(dto.Headers, dto.StartColumn);
            return ToImportFieldMappingDtos(SubmissionImportDomainService.MatchFieldHeaders(mappings, fields, headers));
        }

        // Lưu cột sheet của mọi trường cho dự án + loại văn bản (không đụng DocumentField gốc), chỉ ghi audit các trường có đổi
        public async Task<List<ViewImportFieldMappingDto>> SaveImportFieldMapping(SaveImportFieldMappingDto dto)
        {
            _logger.LogInformation($"{nameof(SaveImportFieldMapping)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await _submissionDomainService.EnsureImportableProjectAsync(dto.ProjectId, await IsAdminAsync(getCurrentUserId()));
            await _submissionDomainService.EnsureDocumentTypeInProjectAsync(dto.ProjectId, dto.DocumentTypeId);
            var choices = dto.Fields
                .Select(field => new ImportFieldMappingChoice(field.DocumentFieldId, field.FieldImport?.Trim() ?? String.Empty, field.ColumnIndex))
                .ToList();
            var headers = SubmissionImportDomainService.ApplyStartColumn(dto.Headers, dto.StartColumn);
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _submissionDomainService.LockImportAsync(dto.ProjectId, dto.DocumentTypeId);
                var mappings = await _submissionDomainService.GetTrackedImportMappingsAsync(dto.ProjectId, dto.DocumentTypeId);
                var fields = await _submissionDomainService.GetDocumentFieldsAsync(dto.DocumentTypeId);
                SubmissionImportDomainService.EnsureValidFieldMappingChoices(mappings, fields, choices, dto.StartColumn);

                var mappingsByFieldId = mappings.ToDictionary(mapping => mapping.DocumentFieldId);
                var oldValues = new List<object>();
                var newValues = new List<object>();
                foreach (var choice in choices)
                {
                    var mapping = mappingsByFieldId[choice.DocumentFieldId];
                    var oldValue = new { mapping.DocumentFieldId, mapping.FieldImport, mapping.OrderFieldImport };
                    if (mapping.UpdateFieldImport(choice.FieldImport, choice.ColumnIndex!.Value + 1, currentUserId, now))
                    {
                        oldValues.Add(oldValue);
                        newValues.Add(new { mapping.DocumentFieldId, mapping.FieldImport, mapping.OrderFieldImport });
                    }
                }

                // Ném 309 khi cột trùng tên nhiều hơn số trường ghép vào tên đó, giống lúc import
                SubmissionImportDomainService.ResolveMappedColumns(headers, mappings);
                if (newValues.Count > 0)
                {
                    AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_IMPORT_FIELD_MAPPING, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Ghép cột import {newValues.Count} trường của dự án Id = {dto.ProjectId}, loại văn bản Id = {dto.DocumentTypeId}",
                        oldValues, newValues, currentUserId);
                    await _unitOfWork.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                return ToImportFieldMappingDtos(SubmissionImportDomainService.MatchFieldHeaders(mappings, fields, []));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(SaveImportFieldMapping)}, projectId={dto.ProjectId}, documentTypeId={dto.DocumentTypeId}");
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<UploadImportExcelResultDto> UploadImportExcel(UploadImportExcelDto dto)
        {
            _logger.LogInformation($"{nameof(UploadImportExcel)}, fileName={dto.File.FileName}, length={dto.File.Length}");
            SubmissionImportDomainService.EnsureValidExcelFile(dto.File.FileName, dto.File.Length);
            var fileKey = SubmissionImportDomainService.BuildExcelFileKey(getCurrentUserId(), GetVietnamTime(), dto.File.FileName);
            await using (var content = dto.File.OpenReadStream())
            {
                await _fileStorageExternal.UploadPrivateAsync(content, fileKey, SubmissionConst.IMPORT_EXCEL_CONTENT_TYPE);
            }

            var sheets = await _excelReaderExternal.GetSheetHeadersAsync(fileKey);
            SubmissionImportDomainService.EnsureAnySheetHasHeader(sheets.Select(sheet => sheet.Headers).ToList());
            return new UploadImportExcelResultDto
            {
                FileKey = fileKey,
                FileName = SubmissionImportDomainService.GetExcelFileName(fileKey),
                Sheets = sheets,
            };
        }

        // Chạy thử import nối thêm từ file Excel đã tải lên, không ghi DB
        public async Task<ViewVerifyImportAppendSubmissionDto> VerifyImportExcelAppend(ImportExcelSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(VerifyImportExcelAppend)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            var currentUserId = getCurrentUserId();
            return await VerifyAppendAsync(dto, _ => ReadImportExcelTableAsync(dto, currentUserId));
        }

        // Chạy thử import điền ô trống từ file Excel đã tải lên, không ghi DB
        public async Task<ViewVerifyImportBlankSubmissionDto> VerifyImportExcelBlank(ImportExcelSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(VerifyImportExcelBlank)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            var currentUserId = getCurrentUserId();
            return await VerifyBlankAsync(dto, _ => ReadImportExcelTableAsync(dto, currentUserId));
        }

        // Chạy thử import ghi đè một trường từ file Excel đã tải lên, không ghi DB
        public async Task<ViewVerifyImportOverwriteSubmissionDto> VerifyImportExcelOverwrite(ImportExcelOverwriteSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(VerifyImportExcelOverwrite)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            return await VerifyOverwriteAsync(dto, ReadImportExcelTableAsync(dto, getCurrentUserId()));
        }

        // Tạo tác vụ nền import nối thêm từ link Google Sheet, trả jobId (id tác vụ)
        public async Task<ViewSubmissionImportJobDto> CreateImportAppendJob(ImportSheetSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateImportAppendJob)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            return await EnqueueImportAsync(dto, SubmissionConst.IMPORT_SOURCE_GOOGLE, SubmissionConst.IMPORT_MODE_APPEND, dto.SheetName);
        }

        // Tạo tác vụ nền import điền ô trống từ link Google Sheet, trả jobId (id tác vụ)
        public async Task<ViewSubmissionImportJobDto> CreateImportBlankJob(ImportSheetSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateImportBlankJob)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            return await EnqueueImportAsync(dto, SubmissionConst.IMPORT_SOURCE_GOOGLE, SubmissionConst.IMPORT_MODE_BLANK, dto.SheetName);
        }

        // Tạo tác vụ nền import ghi đè một trường từ link Google Sheet, trả jobId (id tác vụ)
        public async Task<ViewSubmissionImportJobDto> CreateImportOverwriteJob(ImportOverwriteSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateImportOverwriteJob)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            return await EnqueueImportAsync(dto, SubmissionConst.IMPORT_SOURCE_GOOGLE, SubmissionConst.IMPORT_MODE_OVERWRITE, dto.SheetName);
        }

        // Tạo tác vụ nền import nối thêm từ file Excel, trả jobId (id tác vụ)
        public async Task<ViewSubmissionImportJobDto> CreateImportExcelAppendJob(ImportExcelSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateImportExcelAppendJob)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            SubmissionImportDomainService.EnsureExcelFileOwnedBy(dto.FileKey, getCurrentUserId());
            return await EnqueueImportAsync(dto, SubmissionConst.IMPORT_SOURCE_EXCEL, SubmissionConst.IMPORT_MODE_APPEND,
                SubmissionImportDomainService.GetExcelFileName(dto.FileKey));
        }

        // Tạo tác vụ nền import điền ô trống từ file Excel, trả jobId (id tác vụ)
        public async Task<ViewSubmissionImportJobDto> CreateImportExcelBlankJob(ImportExcelSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateImportExcelBlankJob)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            SubmissionImportDomainService.EnsureExcelFileOwnedBy(dto.FileKey, getCurrentUserId());
            return await EnqueueImportAsync(dto, SubmissionConst.IMPORT_SOURCE_EXCEL, SubmissionConst.IMPORT_MODE_BLANK,
                SubmissionImportDomainService.GetExcelFileName(dto.FileKey));
        }

        // Tạo tác vụ nền import ghi đè một trường từ file Excel, trả jobId (id tác vụ)
        public async Task<ViewSubmissionImportJobDto> CreateImportExcelOverwriteJob(ImportExcelOverwriteSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateImportExcelOverwriteJob)}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            SubmissionImportDomainService.EnsureExcelFileOwnedBy(dto.FileKey, getCurrentUserId());
            return await EnqueueImportAsync(dto, SubmissionConst.IMPORT_SOURCE_EXCEL, SubmissionConst.IMPORT_MODE_OVERWRITE,
                SubmissionImportDomainService.GetExcelFileName(dto.FileKey));
        }

        // Trạng thái tác vụ import của chính người gọi; trạng thái quy về 4 mức cũ của job import (Đang thử lại tính là đang chạy)
        public async Task<ViewSubmissionImportJobDto> FindImportJob(string jobId)
        {
            _logger.LogInformation($"{nameof(FindImportJob)}, jobId={jobId}");
            var backgroundTask = int.TryParse(jobId, out var backgroundTaskId) ? await _backgroundTaskRepository.FindByIdAsync(backgroundTaskId) : null;
            if (backgroundTask == null
                || backgroundTask.Kind != BackgroundTaskConst.KIND_SUBMISSION_IMPORT
                || backgroundTask.CreatedByUserId != getCurrentUserId())
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportJobNotFound);
            }

            var parameters = JsonSerializer.Deserialize<SubmissionImportParametersDto>(backgroundTask.ParametersJson)!;
            return new ViewSubmissionImportJobDto
            {
                JobId = jobId,
                Status = ToImportExportJobStatus(backgroundTask.Status),
                FileName = parameters.FileName,
                ResultMessage = backgroundTask.ResultJson != null
                    ? JsonSerializer.Deserialize<ViewImportSubmissionResultDto>(backgroundTask.ResultJson)!.Message
                    : null,
                ErrorMessage = backgroundTask.ErrorMessage,
            };
        }

        // Cặp có đang import nền không, cho banner Data / QA; chỉ Admin, Leader dự án, thành viên đang hoạt động của cặp xem được
        public async Task<ViewImportRunningSubmissionDto> FindImportRunning(FindImportRunningSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(FindImportRunning)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            await _projectDomainService.EnsurePairViewableAsync(dto.ProjectId, dto.DocumentTypeId, currentUserId, isAdmin);

            var runningTaskId = await _backgroundTaskRepository.FindIdByExclusiveKeyAsync(
                String.Format(SubmissionConst.IMPORT_EXCLUSIVE_KEY_FORMAT, dto.ProjectId, dto.DocumentTypeId));
            var runningTask = runningTaskId != null ? await _backgroundTaskRepository.FindByIdAsync(runningTaskId.Value) : null;
            // Tác vụ có thể vừa chốt giữa hai lần đọc
            if (runningTask?.IsFinished() == true)
            {
                runningTask = null;
            }
            return new ViewImportRunningSubmissionDto
            {
                IsRunning = runningTask != null,
                TaskId = runningTask?.Id,
                StartedDate = runningTask?.StartedDate,
                Progress = runningTask?.Progress,
            };
        }

        // Import nối thêm từ link Google Sheet trong tác vụ nền, kiểm quyền theo người tạo tác vụ
        public async Task ImportAppendFromJob(ImportSheetSubmissionDto dto, string userId, int backgroundTaskId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ImportAppendFromJob)}, userId={userId}, taskId={backgroundTaskId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId, userId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            var source = await LoadAppendSheetAsync(dto, await IsAdminAsync(userId), _ => ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
            await progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ, String.Format(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ_TEXT_FORMAT, source.Table.Rows.Count));
            await ImportAppendAsync(dto, source, userId, ToGoogleAuditSource(dto.Url, dto.SheetName), new ImportTaskContext(backgroundTaskId, progress));
        }

        // Import điền ô trống từ link Google Sheet trong tác vụ nền, kiểm quyền theo người tạo tác vụ
        public async Task ImportBlankFromJob(ImportSheetSubmissionDto dto, string userId, int backgroundTaskId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ImportBlankFromJob)}, userId={userId}, taskId={backgroundTaskId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId, userId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            var source = await LoadProjectSheetAsync(dto, await IsAdminAsync(userId), null, null, _ => ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
            await progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ, String.Format(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ_TEXT_FORMAT, source.Table.Rows.Count));
            await ImportBlankAsync(dto, source, userId, ToGoogleAuditSource(dto.Url, dto.SheetName), new ImportTaskContext(backgroundTaskId, progress));
        }

        // Import ghi đè một trường từ link Google Sheet trong tác vụ nền, kiểm quyền theo người tạo tác vụ
        public async Task ImportOverwriteFromJob(ImportOverwriteSubmissionDto dto, string userId, int backgroundTaskId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ImportOverwriteFromJob)}, userId={userId}, taskId={backgroundTaskId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId, userId);
            await EnsureImportGoogleSheetAsync(dto.ProjectId, dto.Url);
            var source = await LoadOverwriteSheetAsync(dto, await IsAdminAsync(userId), ReadImportGoogleSheetAsync(dto.Url, dto.SheetName));
            await progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ, String.Format(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ_TEXT_FORMAT, source.Table.Rows.Count));
            await ImportOverwriteAsync(dto, source, userId, ToGoogleAuditSource(dto.Url, dto.SheetName), new ImportTaskContext(backgroundTaskId, progress));
        }

        // Import nối thêm từ file Excel trong tác vụ nền, kiểm quyền theo người tạo tác vụ
        public async Task ImportExcelAppendFromJob(ImportExcelSubmissionDto dto, string userId, int backgroundTaskId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ImportExcelAppendFromJob)}, userId={userId}, taskId={backgroundTaskId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId, userId);
            var source = await LoadAppendSheetAsync(dto, await IsAdminAsync(userId), _ => ReadImportExcelTableAsync(dto, userId));
            await progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ, String.Format(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ_TEXT_FORMAT, source.Table.Rows.Count));
            await ImportAppendAsync(dto, source, userId, ToExcelAuditSource(dto), new ImportTaskContext(backgroundTaskId, progress));
        }

        // Import điền ô trống từ file Excel trong tác vụ nền, kiểm quyền theo người tạo tác vụ
        public async Task ImportExcelBlankFromJob(ImportExcelSubmissionDto dto, string userId, int backgroundTaskId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ImportExcelBlankFromJob)}, userId={userId}, taskId={backgroundTaskId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId, userId);
            var source = await LoadProjectSheetAsync(dto, await IsAdminAsync(userId), null, null, _ => ReadImportExcelTableAsync(dto, userId));
            await progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ, String.Format(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ_TEXT_FORMAT, source.Table.Rows.Count));
            await ImportBlankAsync(dto, source, userId, ToExcelAuditSource(dto), new ImportTaskContext(backgroundTaskId, progress));
        }

        // Import ghi đè một trường từ file Excel trong tác vụ nền, kiểm quyền theo người tạo tác vụ
        public async Task ImportExcelOverwriteFromJob(ImportExcelOverwriteSubmissionDto dto, string userId, int backgroundTaskId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ImportExcelOverwriteFromJob)}, userId={userId}, taskId={backgroundTaskId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId, userId);
            var source = await LoadOverwriteSheetAsync(dto, await IsAdminAsync(userId), ReadImportExcelTableAsync(dto, userId));
            await progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ, String.Format(SubmissionConst.IMPORT_PROGRESS_SOURCE_READ_TEXT_FORMAT, source.Table.Rows.Count));
            await ImportOverwriteAsync(dto, source, userId, ToExcelAuditSource(dto), new ImportTaskContext(backgroundTaskId, progress));
        }

        // Phân trang hồ sơ theo bộ lọc, chỉ văn bản mình giữ nếu bị giới hạn phân việc
        public async Task<BaseResponsePagingDto<GetListSubmissionDto>> FindPaging(FindPagingSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > SubmissionConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {SubmissionConst.MAX_PAGE_SIZE}");
            }
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindPaging(dto, restrictedUserId);
        }

        // Link xem bản ký của văn bản ngay trong trình duyệt (sống vài phút), cùng luật xem như chi tiết văn bản; chưa ký thì 352
        public async Task<string> GetSignedFileUrl(int id)
        {
            _logger.LogInformation($"{nameof(GetSignedFileUrl)}, id={id}");
            var submission = await _submissionDomainService.EnsureSubmissionExistsAsync(id);
            await _submissionAssignmentService.EnsureCanViewAsync(submission, getCurrentUserId());
            return _fileStorageExternal.GetTemporaryUrl(submission.GetSignedObjectKey(), submission.FileName, TimeSpan.FromMinutes(SubmissionConst.SIGNED_FILE_URL_MINUTES), isInline: true);
        }

        // Chi tiết hồ sơ kèm vị trí trong danh sách đã lọc
        public async Task<ViewSubmissionDetailDto> FindById(int id, FindSubmissionDetailDto dto)
        {
            _logger.LogInformation($"{nameof(FindById)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var currentUserId = getCurrentUserId();
            await _submissionAssignmentService.EnsureCanViewAsync(await _submissionDomainService.EnsureSubmissionExistsAsync(id), currentUserId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, currentUserId);
            var detail = await _submissionQuery.FindById(id, dto, dto.IncludePosition, restrictedUserId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
            if (detail.ProjectId != dto.ProjectId || detail.DocumentTypeId != dto.DocumentTypeId)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotInDocumentType);
            }
            return detail;
        }

        // Hồ sơ kế sau trong danh sách đã lọc
        public async Task<ViewSubmissionDetailDto> FindNext(int id, SubmissionFilterDto dto)
        {
            _logger.LogInformation($"{nameof(FindNext)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            var nextId = await _submissionQuery.FindNextId(id, dto, restrictedUserId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionPositionOutOfRange);
            return await _submissionQuery.FindById(nextId, dto, false, restrictedUserId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
        }

        // Hồ sơ liền trước trong danh sách đã lọc
        public async Task<ViewSubmissionDetailDto> FindPrevious(int id, SubmissionFilterDto dto)
        {
            _logger.LogInformation($"{nameof(FindPrevious)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            var previousId = await _submissionQuery.FindPreviousId(id, dto, restrictedUserId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionPositionOutOfRange);
            return await _submissionQuery.FindById(previousId, dto, false, restrictedUserId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
        }

        // Đếm hồ sơ theo trạng thái kiểm tra trong danh sách đã lọc
        public async Task<ViewCountSubmissionDto> Count(SubmissionFilterDto dto)
        {
            _logger.LogInformation($"{nameof(Count)}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.Count(dto, restrictedUserId);
        }

        // Tìm văn bản người gọi lưu (CHECK) / chấm QA (QA) gần nhất trong cặp mà còn mở được; chưa có thì trả null
        public async Task<ViewLatestWorkingSubmissionDto?> FindLatestWorking(FindLatestWorkingSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(FindLatestWorking)}, dto={JsonSerializer.Serialize(dto)}");
            var type = dto.Type?.Trim().ToUpperInvariant() ?? String.Empty;
            if (!SubmissionConst.LATEST_WORKING_TYPES.Contains(type))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "type chỉ nhận CHECK hoặc QA");
            }
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var currentUserId = getCurrentUserId();
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, currentUserId);
            return await _submissionQuery.FindLatestWorking([new SubmissionPairDto { ProjectId = dto.ProjectId, DocumentTypeId = dto.DocumentTypeId }],
                type, currentUserId, restrictedUserId);
        }

        // Kiểm tra hồ sơ: lưu dữ liệu sửa + log (kèm cũ → mới từng ô) + audit, chuyển văn bản vừa kiểm cho QA phụ trách; dự án không QA thì tự vào nghiệm thu
        public async Task<ViewCheckSubmissionResultDto> Check(CheckSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(Check)}, dto={JsonSerializer.Serialize(dto)}");
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var currentUserId = getCurrentUserId();
                var roleNames = await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId);
                var isSuperAdmin = PermissionDomainService.IsSuperAdmin(roleNames);
                var isAdmin = PermissionDomainService.IsAdmin(roleNames);
                var project = await _submissionDomainService.EnsureEditableProjectAsync(dto.ProjectId, isSuperAdmin, isAdmin);
                // Khoá cặp trước rồi mới khoá văn bản, cùng chiều Xoá / import / giao việc; ngược chiều thì 2 bên chờ nhau thành deadlock
                await _submissionAssignmentService.LockPairBeforeSubmissionAsync(project, dto.DocumentTypeId);
                // Đọc văn bản có khoá dòng trước mọi luật về văn bản: Xoá / QA cùng văn bản đang chạy thì chờ nó commit rồi xét trên trạng thái mới
                var submission = await _submissionDomainService.EnsureSubmissionExistsForUpdateAsync(dto.Id);
                submission.EnsureBelongsTo(dto.ProjectId, dto.DocumentTypeId);
                await _submissionAssignmentService.EnsureCanCheckAsync(submission, currentUserId);
                var isQaSamplingProject = await IsQaSamplingProjectAsync(project);
                // Dự án chấm mẫu: văn bản đã kiểm của phiếu đang chấm mẫu không sửa được (332) để mẫu không lệch
                var sampleTicket = isQaSamplingProject ? await _qaAssignmentDomainService.EnsureCheckableBySampleAsync(submission) : null;
                // Sửa văn bản QA đạt có thể đưa nó về Chờ QA: khoá dự án (sau cặp, văn bản) để Hoàn tất không chốt Xong trước khi lượt này commit,
                // và đọc lại trạng thái dự án mới nhất cho luật giữ QA đạt khi đang nghiệm thu
                if (submission.StatusQa == SubmissionConst.QA_PASSED)
                {
                    await _submissionDomainService.EnsureEditableProjectLockedAsync(project, isSuperAdmin, isAdmin);
                }
                var mappings = await _submissionDomainService.GetImportMappingsAsync(dto.ProjectId, dto.DocumentTypeId);
                var existingDatas = await _submissionRepository.GetDatasBySubmissionIdAsync(dto.Id);
                // Đã dưới khoá văn bản: mốc lệch nghĩa là người khác (hoặc import / OCR) vừa sửa sau lúc người dùng mở văn bản
                SubmissionDomainService.EnsureVersionUnchanged(submission, existingDatas, dto.VersionDate);
                var userName = (await _userRepository.FindByIdAsync(currentUserId))?.UserName ?? currentUserId;

                var now = GetVietnamTime();
                var inputs = dto.Datas.Select(data => new SubmissionDataInput(data.DocumentFieldId, data.Data)).ToList();
                var plan = SubmissionDomainService.BuildCheckPlan(submission, inputs, mappings, existingDatas, currentUserId, now);
                var log = submission.Check(currentUserId, userName, dto.Note, plan.Changes, now, project.Status == ProjectConst.ACCEPTING, isQaSamplingProject);

                _submissionRepository.AddDatas(plan.DatasToInsert);
                _submissionRepository.AddLog(log);
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_CHECK, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Kiểm tra hồ sơ {submission.FileName} (Id = {dto.Id}) của dự án {project.Name}, sửa {plan.ChangedDataCount} trường",
                    new { StatusCheck = log.OldStatus, Datas = plan.Changes.Select(change => new { change.DocumentFieldId, Data = change.OldData }) },
                    new { StatusCheck = log.NewStatus, Datas = plan.Changes.Select(change => new { change.DocumentFieldId, Data = change.NewData }), log.Note });
                await _unitOfWork.SaveChangesAsync();

                var readyTickets = await _submissionAssignmentService.AssignCheckedToQaAsync(submission, currentUserId, now);
                await _unitOfWork.SaveChangesAsync();
                if (sampleTicket?.Status == QaAssignmentConst.TICKET_STATUS_REJECTED)
                {
                    var nextRound = await TryStartNextSampleRoundAsync(sampleTicket, currentUserId, now);
                    if (nextRound != null)
                    {
                        readyTickets.Add(nextRound);
                    }
                }

                // Dự án không QA: văn bản cuối cùng được kiểm thì dự án tự vào nghiệm thu; dự án có QA chỉ tự chuyển ở ReviewQa
                var isAcceptanceStarted = !project.IsQaEnabled && await TryStartAcceptanceAutomaticallyAsync(project, currentUserId, now);

                await transaction.CommitAsync();
                if (isAcceptanceStarted)
                {
                    await NotifyAcceptanceStartedAutomaticallyAsync(project.Id);
                }
                foreach (var readyTicket in readyTickets)
                {
                    await _notificationService.NotifyAsync(QaSampleNotification.Ready(readyTicket, currentUserId));
                }

                return new ViewCheckSubmissionResultDto
                {
                    SubmissionId = dto.Id,
                    StatusCheck = submission.StatusCheck,
                    StatusQa = submission.StatusQa,
                    ChangedDataCount = plan.ChangedDataCount,
                    LogId = log.Id,
                    VersionDate = SubmissionDomainService.GetVersionDate(submission, existingDatas.Concat(plan.DatasToInsert)),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Check)}, id={dto.Id}");
                await transaction.RollbackAsync();
                throw;
            }
        }

        // Phân trang lịch sử kiểm tra của một hồ sơ
        public async Task<BaseResponsePagingDto<GetListSubmissionLogDto>> FindLogPaging(int id, FindPagingSubmissionLogDto dto)
        {
            _logger.LogInformation($"{nameof(FindLogPaging)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionAssignmentService.EnsureCanViewAsync(await _submissionDomainService.EnsureSubmissionExistsAsync(id), getCurrentUserId());
            return await _submissionQuery.FindLogPaging(id, dto);
        }

        // Phân trang hồ sơ màn QA kèm số đếm theo trạng thái QA
        public async Task<BaseResponsePagingDto<GetListQaSubmissionDto>> FindQaPaging(FindPagingQaSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(FindQaPaging)}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > SubmissionConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {SubmissionConst.MAX_PAGE_SIZE}");
            }
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindQaPaging(dto, restrictedUserId);
        }

        // Chi tiết hồ sơ màn QA kèm vị trí trong danh sách đã lọc
        public async Task<ViewQaSubmissionDetailDto> FindQaById(int id, FindQaSubmissionDetailDto dto)
        {
            _logger.LogInformation($"{nameof(FindQaById)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var currentUserId = getCurrentUserId();
            await _submissionAssignmentService.EnsureCanViewAsync(await _submissionDomainService.EnsureSubmissionExistsAsync(id), currentUserId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, currentUserId);
            var detail = await _submissionQuery.FindQaById(id, dto, dto.IncludePosition, restrictedUserId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotFound);
            if (detail.ProjectId != dto.ProjectId || detail.DocumentTypeId != dto.DocumentTypeId)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionNotInDocumentType);
            }
            return detail;
        }

        // Chấm QA Đạt / Không đạt (dự án không QA → 345): lưu log QA, cập nhật người giữ / phiếu, chốt phiếu FULL, tự vào nghiệm thu khi đủ, báo người nhập khi bị trả lại
        public async Task<ViewQaResultDto> ReviewQa(ReviewQaSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(ReviewQa)}, dto={JsonSerializer.Serialize(dto)}");
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var currentUserId = getCurrentUserId();
                var roleNames = await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId);
                var isSuperAdmin = PermissionDomainService.IsSuperAdmin(roleNames);
                var isAdmin = PermissionDomainService.IsAdmin(roleNames);
                var project = await _submissionDomainService.EnsureEditableProjectAsync(dto.ProjectId, isSuperAdmin, isAdmin);
                project.EnsureQaEnabled();
                var isQaSamplingProject = await IsQaSamplingProjectAsync(project);
                if (isQaSamplingProject)
                {
                    project.EnsureSampleReviewable();
                }
                // Khoá cặp rồi mới khoá văn bản như Check: 2 lượt chấm / Xoá cùng văn bản chạy lần lượt, không deadlock với Xoá / giao việc
                await _submissionAssignmentService.LockPairBeforeSubmissionAsync(project, dto.DocumentTypeId);
                var submission = await _submissionDomainService.EnsureSubmissionExistsForUpdateAsync(dto.Id);
                submission.EnsureBelongsTo(dto.ProjectId, dto.DocumentTypeId);
                // Không đạt tạo văn bản chặn nghiệm thu: khoá dự án (sau cặp, văn bản) để Hoàn tất đang đếm không chốt Xong trước khi lượt này commit
                if (dto.Result == SubmissionConst.QA_FAILED)
                {
                    await _submissionDomainService.EnsureEditableProjectLockedAsync(project, isSuperAdmin, isAdmin);
                }
                // QA chấm trên bản đã cũ thì không cho lưu; đọc dưới khoá văn bản
                var existingDatas = await _submissionRepository.GetDatasBySubmissionIdAsync(dto.Id);
                SubmissionDomainService.EnsureVersionUnchanged(submission, existingDatas, dto.VersionDate);
                var qaTicket = await _qaAssignmentDomainService.EnsureReviewableAsync(submission, currentUserId, PermissionDomainService.IsAdmin(roleNames), isQaSamplingProject);
                var mappings = await _submissionDomainService.GetImportMappingsAsync(dto.ProjectId, dto.DocumentTypeId);
                var userName = (await _userRepository.FindByIdAsync(currentUserId))?.UserName ?? currentUserId;

                var now = GetVietnamTime();
                var qaLog = submission.ReviewQa(dto.Result, dto.Reason, dto.WrongDocumentFieldIds,
                    mappings.Select(mapping => mapping.DocumentFieldId).ToList(), currentUserId, userName, now);

                _submissionRepository.AddQaLog(qaLog);
                await _unitOfWork.SaveChangesAsync();

                var wrongFields = qaLog.CreateWrongFields(dto.WrongDocumentFieldIds, currentUserId, now);
                _submissionRepository.AddQaLogFields(wrongFields);
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_QA, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"QA hồ sơ {submission.FileName} (Id = {dto.Id}) của dự án {project.Name}: {(qaLog.NewStatusQa == SubmissionConst.QA_PASSED ? "Đạt" : "Không đạt")}",
                    new { qaLog.OldStatusCheck, qaLog.OldStatusQa },
                    new { qaLog.NewStatusCheck, qaLog.NewStatusQa, qaLog.Reason, WrongDocumentFieldIds = wrongFields.Select(field => field.DocumentFieldId) });
                await _unitOfWork.SaveChangesAsync();

                var dataHolderUserId = await _submissionAssignmentService.ApplyQaResultToAssignmentAsync(submission, qaLog.NewStatusQa, currentUserId, now);
                await _unitOfWork.SaveChangesAsync();

                // Phiếu chấm mẫu đang chấm: cập nhật số mẫu đã chấm / sai, đủ điều kiện thì chốt đạt (ngoài mẫu tự đạt) hoặc trượt (trả cả phiếu)
                NotifyRequestDto? sampleConcluded = null;
                if (qaTicket != null && qaTicket.IsSample() && qaTicket.Status == QaAssignmentConst.TICKET_STATUS_ACTIVE)
                {
                    sampleConcluded = await ConcludeSampleTicketAsync(qaTicket, project, currentUserId, now);
                }

                if (qaTicket != null && await _qaAssignmentDomainService.TryPassFullTicketAsync(qaTicket, currentUserId, now))
                {
                    AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_CONCLUDE, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Phiếu #{qaTicket.Id} FULL ĐẠT ({qaTicket.DocumentCount} văn bản) của dự án {project.Name}",
                        new { qaTicket.Id, Status = QaAssignmentConst.TICKET_STATUS_ACTIVE }, new { qaTicket.Id, qaTicket.Status, qaTicket.ConcludedDate });
                    await _unitOfWork.SaveChangesAsync();
                }

                // Văn bản cuối cùng QA đạt thì dự án tự vào nghiệm thu; dự án có QA chỉ tự chuyển ở đây (không QA thì ở Check), không tự sang Xong
                var isAcceptanceStarted = qaLog.NewStatusQa == SubmissionConst.QA_PASSED && await TryStartAcceptanceAutomaticallyAsync(project, currentUserId, now);

                await transaction.CommitAsync();
                if (isAcceptanceStarted)
                {
                    await NotifyAcceptanceStartedAutomaticallyAsync(project.Id);
                }

                // Chỉ người nhập đang giữ văn bản nhận tin từng văn bản; không ai giữ thì Leader chỉ thấy ở tổng hợp cuối ngày
                if (qaLog.NewStatusQa == SubmissionConst.QA_FAILED && dataHolderUserId != null)
                {
                    await _notificationService.NotifyAsync(new NotifyRequestDto
                    {
                        Type = NotificationConst.TYPE_QA_RETURNED,
                        ProjectId = dto.ProjectId,
                        DocumentTypeId = dto.DocumentTypeId,
                        UserIds = [dataHolderUserId],
                        ActorUserId = currentUserId,
                        ExcludeActor = true,
                        SubmissionIds = [dto.Id],
                    });
                }
                if (sampleConcluded != null)
                {
                    await _notificationService.NotifyAsync(sampleConcluded);
                }

                return new ViewQaResultDto
                {
                    SubmissionId = dto.Id,
                    StatusCheck = submission.StatusCheck,
                    StatusQa = submission.StatusQa,
                    QaReason = submission.QaReason,
                    WrongDocumentFieldIds = wrongFields.Select(field => field.DocumentFieldId).ToList(),
                    QaLogId = qaLog.Id,
                    VersionDate = SubmissionDomainService.GetVersionDate(submission, existingDatas),
                    QaTicketId = qaTicket?.Id,
                    TicketStatus = qaTicket?.Status,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ReviewQa)}, id={dto.Id}");
                await transaction.RollbackAsync();
                throw;
            }
        }

        // Phân trang lịch sử QA của một hồ sơ
        public async Task<BaseResponsePagingDto<GetListSubmissionQaLogDto>> FindQaLogPaging(int id, FindPagingSubmissionQaLogDto dto)
        {
            _logger.LogInformation($"{nameof(FindQaLogPaging)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionAssignmentService.EnsureCanViewAsync(await _submissionDomainService.EnsureSubmissionExistsAsync(id), getCurrentUserId());
            return await _submissionQuery.FindQaLogPaging(id, dto);
        }

        // Liệt kê giá trị của một trường trong danh sách đã lọc, dùng cho ô lọc
        public async Task<List<GetListSubmissionFieldValueDto>> FindFieldValues(FindSubmissionFieldValueDto dto)
        {
            _logger.LogInformation($"{nameof(FindFieldValues)}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            await _submissionDomainService.EnsureDocumentFieldInProjectAsync(dto.ProjectId, dto.DocumentTypeId, dto.DocumentFieldId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindFieldValues(dto, restrictedUserId);
        }

        // Cây hồ sơ / hộp kèm số văn bản theo bộ lọc
        public async Task<ViewSubmissionTreeDto> FindTree(FindSubmissionTreeDto dto)
        {
            _logger.LogInformation($"{nameof(FindTree)}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindTree(dto, restrictedUserId);
        }

        // Lịch sử kiểm tra cả cặp; Data / QA chỉ thấy lịch sử văn bản mình đang giữ
        public async Task<BaseResponsePagingDto<GetListProjectSubmissionLogDto>> FindProjectLogPaging(FindPagingProjectSubmissionLogDto dto)
        {
            _logger.LogInformation($"{nameof(FindProjectLogPaging)}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.FromDate.HasValue && dto.ToDate.HasValue && dto.FromDate.Value.Date > dto.ToDate.Value.Date)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Từ ngày không được sau đến ngày");
            }
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindProjectLogPaging(dto, restrictedUserId);
        }

        // Tổng hợp số văn bản / ô dữ liệu của cặp; Data / QA chỉ tính văn bản mình đang giữ
        public async Task<ViewSubmissionSummaryDto> FindSummary(FindSubmissionSummaryDto dto)
        {
            _logger.LogInformation($"{nameof(FindSummary)}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindSummary(dto.ProjectId, dto.DocumentTypeId, restrictedUserId);
        }

        // Số văn bản được kiểm / QA đạt theo ngày; Data / QA chỉ tính văn bản mình đang giữ
        public async Task<ViewProgressDailyStatsDto> FindProgressDailyStats(FindProgressStatsDto dto)
        {
            _logger.LogInformation($"{nameof(FindProgressDailyStats)}, dto={JsonSerializer.Serialize(dto)}");
            var (fromDate, toDate) = NormalizeQaStatsDateRange(dto.FromDate, dto.ToDate);
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindProgressDailyStats([new SubmissionPairDto { ProjectId = dto.ProjectId, DocumentTypeId = dto.DocumentTypeId }],
                fromDate, toDate, restrictedUserId);
        }

        // Năng suất theo người (Data + QA) trong khoảng ngày, không phụ thuộc QA; Data / QA chỉ thấy dòng của mình
        public async Task<ViewProgressUserStatsDto> FindProgressUserStats(FindProgressStatsDto dto)
        {
            _logger.LogInformation($"{nameof(FindProgressUserStats)}, dto={JsonSerializer.Serialize(dto)}");
            var (fromDate, toDate) = NormalizeQaStatsDateRange(dto.FromDate, dto.ToDate);
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindProgressUserStats(dto.ProjectId, dto.DocumentTypeId, fromDate, toDate, restrictedUserId);
        }

        // Thống kê QA tổng trong khoảng ngày; Data / QA chỉ tính lượt chấm trên văn bản mình đang giữ
        public async Task<ViewQaStatsSummaryDto> FindQaStatsSummary(FindQaStatsDto dto)
        {
            _logger.LogInformation($"{nameof(FindQaStatsSummary)}, dto={JsonSerializer.Serialize(dto)}");
            var (fromDate, toDate) = NormalizeQaStatsDateRange(dto.FromDate, dto.ToDate);
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());

            var summary = await _submissionQuery.FindQaStatsSummary(dto, fromDate, toDate.AddDays(1), restrictedUserId);
            summary.FromDate = fromDate;
            summary.ToDate = toDate;
            return summary;
        }

        // Tỉ lệ sai theo trường; Data / QA chỉ tính lượt chấm trên văn bản mình đang giữ
        public async Task<List<GetListQaFieldStatsDto>> FindQaFieldStats(FindQaStatsDto dto)
        {
            _logger.LogInformation($"{nameof(FindQaFieldStats)}, dto={JsonSerializer.Serialize(dto)}");
            var (fromDate, toDate) = NormalizeQaStatsDateRange(dto.FromDate, dto.ToDate);
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindQaFieldStats(dto, fromDate, toDate.AddDays(1), restrictedUserId);
        }

        // Thống kê QA theo người nhập; Data / QA chỉ tính lượt chấm trên văn bản mình đang giữ
        public async Task<BaseResponsePagingDto<GetListQaEntryUserStatsDto>> FindQaEntryUserStatsPaging(FindPagingQaEntryUserStatsDto dto)
        {
            _logger.LogInformation($"{nameof(FindQaEntryUserStatsPaging)}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > SubmissionConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {SubmissionConst.MAX_PAGE_SIZE}");
            }
            if (dto.OrderBy is not (null or SubmissionConst.QA_STATS_ORDER_REVIEW or SubmissionConst.QA_STATS_ORDER_ACCURACY))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"orderBy chỉ nhận {SubmissionConst.QA_STATS_ORDER_REVIEW} hoặc {SubmissionConst.QA_STATS_ORDER_ACCURACY}");
            }
            var (fromDate, toDate) = NormalizeQaStatsDateRange(dto.FromDate, dto.ToDate);
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, getCurrentUserId());
            return await _submissionQuery.FindQaEntryUserStatsPaging(dto, fromDate, toDate.AddDays(1), restrictedUserId);
        }

        // Trục thời gian gộp các lần kiểm tra và QA của một hồ sơ
        public async Task<List<GetListSubmissionTimelineDto>> FindTimeline(int id)
        {
            _logger.LogInformation($"{nameof(FindTimeline)}, id={id}");
            await _submissionAssignmentService.EnsureCanViewAsync(await _submissionDomainService.EnsureSubmissionExistsAsync(id), getCurrentUserId());
            return await _submissionQuery.FindTimeline(id);
        }

        // Admin xoá mềm nhiều hồ sơ kèm dữ liệu (đã kiểm tra chỉ SuperAdmin), khoá cặp như import, gỡ người giữ, dự án đủ điều kiện thì tự vào nghiệm thu
        public async Task<ViewDeleteSubmissionResultDto> Delete(DeleteSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(Delete)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var roleNames = await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId);
            var isAdmin = PermissionDomainService.IsAdmin(roleNames);
            SubmissionDomainService.EnsureCanDelete(isAdmin);
            var isSuperAdmin = PermissionDomainService.IsSuperAdmin(roleNames);
            var project = await _submissionDomainService.EnsureEditableProjectAsync(dto.ProjectId, isSuperAdmin, isAdmin);
            var now = GetVietnamTime();

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _submissionDomainService.LockImportAsync(dto.ProjectId, dto.DocumentTypeId);
                var submissions = await _submissionDomainService.GetSubmissionsToDeleteAsync(dto.ProjectId, dto.DocumentTypeId, dto.Ids);
                await _qaAssignmentDomainService.EnsureDeletableAsync(submissions);
                // Dự án Lưu trữ: Admin được như SuperAdmin, kể cả xoá văn bản đã kiểm
                _submissionDomainService.EnsureCheckedDeletable(submissions, isSuperAdmin || (isAdmin && project.Status == ProjectConst.ARCHIVED));
                foreach (var submission in submissions)
                {
                    submission.Delete(currentUserId, now);
                }

                var deletedDataCount = await _submissionRepository.SoftDeleteDatasBySubmissionIdsAsync(
                    submissions.Select(submission => submission.Id).ToList(), currentUserId, now);
                AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_DELETE, AuditLogConstants.ACTION_TYPE_DELETE,
                    $"Xóa {submissions.Count} hồ sơ của dự án {project.Name}, loại văn bản Id = {dto.DocumentTypeId}",
                    submissions.Select(submission => new { submission.Id, submission.FileName, submission.ProfileRange, submission.Box, submission.StatusCheck, submission.StatusQa }));
                await _unitOfWork.SaveChangesAsync();

                // Gỡ người giữ, trừ phiếu, xét DONE trên văn bản vừa xoá; rồi mới đếm nghiệm thu vì đếm trên DB đã lưu xoá
                var readyTickets = await _submissionAssignmentService.ReleaseDeletedSubmissionsAsync(submissions, currentUserId, now);
                await _unitOfWork.SaveChangesAsync();
                var isAcceptanceStarted = await TryStartAcceptanceAutomaticallyAsync(project, currentUserId, now);

                await transaction.CommitAsync();
                if (isAcceptanceStarted)
                {
                    await NotifyAcceptanceStartedAutomaticallyAsync(project.Id);
                }
                foreach (var readyTicket in readyTickets)
                {
                    await _notificationService.NotifyAsync(QaSampleNotification.Ready(readyTicket, currentUserId));
                }
                return new ViewDeleteSubmissionResultDto
                {
                    DeletedSubmissionCount = submissions.Count,
                    DeletedDataCount = deletedDataCount,
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Delete)}, projectId={dto.ProjectId}, documentTypeId={dto.DocumentTypeId}");
                await transaction.RollbackAsync();
                throw;
            }
        }

        // Xuất Excel hồ sơ theo bộ lọc, trả file ngay; Leader thiếu quyền xem mọi văn bản chỉ xuất văn bản mình giữ
        public async Task<ExportFileDto> ExportExcel(ExportSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(ExportExcel)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            await EnsureExportableAsync(dto, currentUserId);
            dto.Columns = SubmissionDomainService.NormalizeExportColumns(dto.Columns);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, currentUserId);
            await EnsureExportRowLimitAsync(dto, restrictedUserId, SubmissionConst.EXPORT_EXCEL_MAX_ROWS, SubmissionConst.EXPORT_EXCEL_TOO_MANY_ROWS_MESSAGE);
            var table = await _submissionQuery.FindExportTable(dto, restrictedUserId);
            return _excelExternal.CreateTable($"{table.ProjectName}_{table.DocumentTypeName}_{GetVietnamTime():yyyyMMddHHmm}", table.DocumentTypeName,
                table.Headers, table.Rows);
        }

        // Tạo tác vụ nền xuất Excel hồ sơ theo bộ lọc, trả jobId (id tác vụ); objectKey sinh một lần để chạy lại ghi đè đúng file
        public async Task<ViewSubmissionExportJobDto> CreateExportJob(ExportSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateExportJob)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            await EnsureExportableAsync(dto, currentUserId);
            dto.Columns = SubmissionDomainService.NormalizeExportColumns(dto.Columns);
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, currentUserId);
            await EnsureExportRowLimitAsync(dto, restrictedUserId, SubmissionConst.EXPORT_EXCEL_MAX_ROWS, SubmissionConst.EXPORT_EXCEL_TOO_MANY_ROWS_MESSAGE);
            var names = await _submissionQuery.FindExportName(dto.ProjectId, dto.DocumentTypeId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);

            var now = GetVietnamTime();
            var parameters = new SubmissionExportParametersDto
            {
                RestrictedUserId = restrictedUserId,
                FileName = $"{names.ProjectName}_{names.DocumentTypeName}_{now:yyyyMMddHHmm}.xlsx",
                ObjectKey = $"{SubmissionConst.EXPORT_OBJECT_KEY_PREFIX}/{now:yyyyMMdd}/{Guid.NewGuid():N}.xlsx",
                Request = JsonSerializer.SerializeToElement(dto),
            };
            var backgroundTaskId = await _backgroundTaskService.EnqueueAsync(BackgroundTaskConst.KIND_SUBMISSION_EXPORT_EXCEL, dto.ProjectId, dto.DocumentTypeId,
                dto.RequestId ?? Guid.NewGuid(), parameters,
                String.Format(SubmissionConst.EXPORT_EXCEL_EXCLUSIVE_KEY_FORMAT, currentUserId, dto.ProjectId, dto.DocumentTypeId));

            return new ViewSubmissionExportJobDto
            {
                JobId = backgroundTaskId.ToString(),
                Status = BackgroundJobConst.STATUS_WAITING,
                FileName = parameters.FileName,
            };
        }

        // Trạng thái tác vụ xuất Excel của chính người gọi; xong thì sinh link tải mới mỗi lần gọi, file đã bị dọn → 352
        public async Task<ViewSubmissionExportJobDto> FindExportJob(string jobId)
        {
            _logger.LogInformation($"{nameof(FindExportJob)}, jobId={jobId}");
            var backgroundTask = await FindOwnExportTaskAsync(jobId, BackgroundTaskConst.KIND_SUBMISSION_EXPORT_EXCEL);
            var parameters = JsonSerializer.Deserialize<SubmissionExportParametersDto>(backgroundTask.ParametersJson)!;
            string? downloadUrl = null;
            if (backgroundTask.Status == BackgroundTaskConst.STATUS_SUCCEEDED)
            {
                var objectKey = JsonSerializer.Deserialize<SubmissionExportResultDto>(backgroundTask.ResultJson!)!.ObjectKey;
                if (!await _fileStorageExternal.ExistsAsync(objectKey))
                {
                    throw new UserFriendlyException(ErrorCodes.ConstructionErrorExportFileExpired);
                }
                downloadUrl = _fileStorageExternal.GetTemporaryUrl(objectKey, parameters.FileName,
                    TimeSpan.FromMinutes(SubmissionConst.EXPORT_DOWNLOAD_URL_MINUTES));
            }

            return new ViewSubmissionExportJobDto
            {
                JobId = jobId,
                Status = ToImportExportJobStatus(backgroundTask.Status),
                FileName = parameters.FileName,
                DownloadUrl = downloadUrl,
                ErrorMessage = backgroundTask.ErrorMessage,
            };
        }

        // Tác vụ nền dựng file Excel ra file tạm rồi tải lên MinIO; kiểm lại quyền, bộ lọc và trần theo người tạo vì dữ liệu có thể đổi khi chờ
        public async Task<SubmissionExportResultDto> ExportExcelFromJob(ExportSubmissionDto dto, string userId, string? restrictedUserId, string objectKey,
            IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ExportExcelFromJob)}, userId={userId}, objectKey={objectKey}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureExportableAsync(dto, userId);
            await EnsureExportRowLimitAsync(dto, restrictedUserId, SubmissionConst.EXPORT_EXCEL_MAX_ROWS, SubmissionConst.EXPORT_EXCEL_TOO_MANY_ROWS_MESSAGE);
            var table = await _submissionQuery.FindExportTable(dto, restrictedUserId);
            List<ExcelTableDto> sheets = [new ExcelTableDto { SheetName = table.DocumentTypeName, Headers = table.Headers, Rows = table.Rows }];
            if (dto.IncludeProfileSummary)
            {
                // Bảng gộp theo hồ sơ: sheet thứ 2 sau sheet dữ liệu
                var source = await _submissionQuery.FindProfileSummarySource(dto, restrictedUserId);
                var summary = SubmissionDomainService.BuildProfileSummary(source.FieldNames, source.Submissions);
                sheets.Add(new ExcelTableDto { SheetName = ProfileSummaryConst.SHEET_NAME, Headers = summary.Headers, Rows = summary.Rows, RightAlignedColumnIndexes = summary.NumberColumnIndexes });
            }
            await progress.ReportAsync(SubmissionConst.EXPORT_PROGRESS_DATA_READ, SubmissionConst.EXPORT_PROGRESS_DATA_READ_TEXT);

            var tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
            try
            {
                await using (var tempFile = new FileStream(tempFilePath, FileMode.CreateNew, FileAccess.ReadWrite))
                {
                    _excelExternal.WriteMultiSheetTable(tempFile, sheets);
                    await progress.ReportAsync(SubmissionConst.EXPORT_PROGRESS_FILE_BUILT, SubmissionConst.EXPORT_PROGRESS_FILE_BUILT_TEXT);
                    tempFile.Position = 0;
                    await _fileStorageExternal.UploadPrivateAsync(tempFile, objectKey, SubmissionConst.EXPORT_EXCEL_CONTENT_TYPE);
                }
                await progress.ReportAsync(SubmissionConst.EXPORT_PROGRESS_UPLOADED, SubmissionConst.EXPORT_PROGRESS_UPLOADED_TEXT);
            }
            finally
            {
                File.Delete(tempFilePath);
            }
            return new SubmissionExportResultDto { ObjectKey = objectKey };
        }

        // Tên các tab của Google Sheet sẽ xuất vào, đọc bằng tài khoản Gmail đã kết nối
        public async Task<List<string>> GetExportSheetNames(GetExportSheetNamesDto dto)
        {
            _logger.LogInformation($"{nameof(GetExportSheetNames)}, dto={JsonSerializer.Serialize(dto)}");
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId);
            return await ReadExportSheetNamesAsync(dto.Url);
        }

        // Tạo tác vụ nền xuất hồ sơ ra Google Sheet theo bộ lọc; kiểm tài khoản Google, link, tab ngay để báo lỗi trước khi tạo tác vụ.
        // Khoá theo tab: người khác đang ghi cùng tab → 212
        public async Task<ViewSubmissionExportSheetJobDto> CreateExportSheetJob(ExportSheetSubmissionDto dto)
        {
            _logger.LogInformation($"{nameof(CreateExportSheetJob)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            await EnsureExportableAsync(dto, currentUserId);
            dto.Columns = SubmissionDomainService.NormalizeExportColumns(dto.Columns);
            SubmissionDomainService.EnsureExportStartRowValid(dto.StartRow);
            SubmissionDomainService.EnsureExportSheetNotProfileSummary(dto.SheetName, dto.IncludeProfileSummary);
            var sheetNames = await ReadExportSheetNamesAsync(dto.Url);
            if (!sheetNames.Contains(dto.SheetName))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorSheetNotFound);
            }
            var restrictedUserId = await _submissionAssignmentService.ResolveRestrictedUserIdAsync(dto.ProjectId, dto.DocumentTypeId, currentUserId);
            await EnsureExportRowLimitAsync(dto, restrictedUserId, SubmissionConst.EXPORT_SHEET_MAX_ROWS, SubmissionConst.EXPORT_SHEET_TOO_MANY_ROWS_MESSAGE);

            var parameters = new SubmissionExportParametersDto
            {
                RestrictedUserId = restrictedUserId,
                FileName = dto.SheetName,
                Request = JsonSerializer.SerializeToElement(dto),
            };
            var backgroundTaskId = await _backgroundTaskService.EnqueueAsync(BackgroundTaskConst.KIND_SUBMISSION_EXPORT_SHEET, dto.ProjectId, dto.DocumentTypeId,
                dto.RequestId ?? Guid.NewGuid(), parameters,
                String.Format(SubmissionConst.EXPORT_SHEET_EXCLUSIVE_KEY_FORMAT, _googleSheetExternal.ExtractSpreadsheetId(dto.Url), dto.SheetName));

            return new ViewSubmissionExportSheetJobDto
            {
                JobId = backgroundTaskId.ToString(),
                Status = BackgroundJobConst.STATUS_WAITING,
            };
        }

        // Trạng thái tác vụ xuất Google Sheet của chính người gọi; tác vụ khác loại / của người khác coi như không có
        public async Task<ViewSubmissionExportSheetJobDto> FindExportSheetJob(string jobId)
        {
            _logger.LogInformation($"{nameof(FindExportSheetJob)}, jobId={jobId}");
            var backgroundTask = await FindOwnExportTaskAsync(jobId, BackgroundTaskConst.KIND_SUBMISSION_EXPORT_SHEET);
            return new ViewSubmissionExportSheetJobDto
            {
                JobId = jobId,
                Status = ToImportExportJobStatus(backgroundTask.Status),
                ErrorMessage = backgroundTask.ErrorMessage,
            };
        }

        // Tác vụ nền ghi hồ sơ ra Google Sheet; kiểm lại quyền, bộ lọc và trần theo người tạo. Chạy lại ghi đúng vùng cũ (ghi trước, xoá dòng dư sau)
        public async Task ExportSheetFromJob(ExportSheetSubmissionDto dto, string userId, string? restrictedUserId, IBackgroundTaskProgress progress)
        {
            _logger.LogInformation($"{nameof(ExportSheetFromJob)}, userId={userId}, dto={JsonSerializer.Serialize(dto)}");
            await EnsureExportableAsync(dto, userId);
            await EnsureExportRowLimitAsync(dto, restrictedUserId, SubmissionConst.EXPORT_SHEET_MAX_ROWS, SubmissionConst.EXPORT_SHEET_TOO_MANY_ROWS_MESSAGE);
            var table = await _submissionQuery.FindExportTable(dto, restrictedUserId);
            await progress.ReportAsync(SubmissionConst.EXPORT_PROGRESS_DATA_READ, SubmissionConst.EXPORT_PROGRESS_DATA_READ_TEXT);
            var account = await _projectConfigService.GetSpreadsheetAccount();
            await _googleSheetExternal.WriteTableAsync(account, dto.Url, dto.SheetName, dto.StartRow, table.Headers, table.Rows);
            if (!dto.IncludeProfileSummary)
            {
                return;
            }

            // Bảng gộp theo hồ sơ ghi sau tab dữ liệu nên lỗi ở đây không làm mất tab dữ liệu đã ghi
            await progress.ReportAsync(SubmissionConst.EXPORT_PROGRESS_FILE_BUILT, SubmissionConst.EXPORT_PROGRESS_SHEET_WRITTEN_TEXT);
            var source = await _submissionQuery.FindProfileSummarySource(dto, restrictedUserId);
            var summary = SubmissionDomainService.BuildProfileSummary(source.FieldNames, source.Submissions);
            await _googleSheetExternal.ReplaceTableAsync(account, dto.Url, ProfileSummaryConst.SHEET_NAME, summary.Headers, summary.Rows);
        }

        // Kiểm chung trước khi xuất (route đồng bộ, tạo tác vụ, chạy tác vụ): loại văn bản đọc được, Admin / Leader dự án, lọc trường, phiếu QA
        private async Task EnsureExportableAsync(ExportSubmissionDto dto, string userId)
        {
            await _submissionDomainService.EnsureReadableDocumentTypeAsync(dto.ProjectId, dto.DocumentTypeId);
            await EnsureAdminOrProjectLeaderAsync(dto.ProjectId, userId);
            await EnsureFieldFilterValidAsync(dto);
            await EnsureQaTicketFilterVisibleAsync(dto, userId);
        }

        // Đếm trước khi đọc dữ liệu: quá trần → 322 với câu theo loại xuất, không cắt bớt
        private async Task EnsureExportRowLimitAsync(ExportSubmissionDto dto, string? restrictedUserId, int maxRows, string message)
        {
            if (await _submissionQuery.CountExport(dto, restrictedUserId) > maxRows)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorExportTooManyRows, message);
            }
        }

        // Tác vụ xuất đúng Kind của chính người gọi; jobId không phải số, không có, đã dọn, khác loại, của người khác → 326
        private async Task<BackgroundTask> FindOwnExportTaskAsync(string jobId, string kind)
        {
            var backgroundTask = int.TryParse(jobId, out var backgroundTaskId) ? await _backgroundTaskRepository.FindByIdAsync(backgroundTaskId) : null;
            if (backgroundTask == null || backgroundTask.Kind != kind || backgroundTask.CreatedByUserId != getCurrentUserId())
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorExportJobNotFound);
            }
            return backgroundTask;
        }

        // Quy trạng thái tác vụ nền về 4 mức cũ của job import / xuất mà FE đang dùng (Đang thử lại tính là đang chạy)
        private static int ToImportExportJobStatus(int backgroundTaskStatus)
        {
            return backgroundTaskStatus switch
            {
                BackgroundTaskConst.STATUS_WAITING => BackgroundJobConst.STATUS_WAITING,
                BackgroundTaskConst.STATUS_SUCCEEDED => BackgroundJobConst.STATUS_SUCCEEDED,
                BackgroundTaskConst.STATUS_FAILED => BackgroundJobConst.STATUS_FAILED,
                _ => BackgroundJobConst.STATUS_RUNNING,
            };
        }

        // Chặn Sheet đồng bộ của mọi dự án (kể cả dự án đang xuất) trước khi dùng tài khoản Gmail chung đọc tên tab
        private async Task<List<string>> ReadExportSheetNamesAsync(string url)
        {
            await _projectDomainService.EnsureGoogleSheetNotUsedByProjectAsync(_googleSheetExternal.ExtractSpreadsheetId(url));
            var account = await _projectConfigService.GetSpreadsheetAccount();
            return await _googleSheetExternal.GetSheetNamesAsync(account, url);
        }

        // Lọc trường trống phải chọn trường thuộc cấu hình dự án (không thì 311, tránh trường lạ ra mọi văn bản) và không gửi kèm giá trị lọc của cùng trường
        private async Task EnsureFieldFilterValidAsync(ISubmissionFilter filter)
        {
            var fieldFilters = new[]
            {
                (Index: 1, DocumentFieldId: filter.DocumentFieldId1, FieldValue: filter.FieldValue1, IsEmpty: filter.IsEmpty1),
                (Index: 2, DocumentFieldId: filter.DocumentFieldId2, FieldValue: filter.FieldValue2, IsEmpty: filter.IsEmpty2),
            }.Where(f => f.IsEmpty == true).ToList();
            foreach (var fieldFilter in fieldFilters)
            {
                if (!fieldFilter.DocumentFieldId.HasValue)
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest, $"Lọc trường trống cần chọn trường (documentFieldId{fieldFilter.Index})");
                }
                if (!string.IsNullOrWhiteSpace(fieldFilter.FieldValue))
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest,
                        $"Không gửi cùng lúc giá trị lọc và lọc trường trống cho cùng một trường (fieldValue{fieldFilter.Index}, isEmpty{fieldFilter.Index})");
                }
            }
            foreach (var documentFieldId in fieldFilters.Select(f => f.DocumentFieldId!.Value).Distinct())
            {
                await _submissionDomainService.EnsureDocumentFieldInProjectAsync(filter.ProjectId, filter.DocumentTypeId, documentFieldId);
            }
        }

        private Task EnsureQaTicketFilterVisibleAsync(ISubmissionFilter filter)
        {
            return EnsureQaTicketFilterVisibleAsync(filter, getCurrentUserId());
        }

        // Như bản trên nhưng theo userId truyền vào, cho tác vụ nền không có người gọi HTTP
        private async Task EnsureQaTicketFilterVisibleAsync(ISubmissionFilter filter, string userId)
        {
            if (filter.QaTicketId is int qaTicketId)
            {
                await _qaAssignmentDomainService.EnsureVisibleTicketAsync(qaTicketId, userId);
            }
        }

        private async Task<ViewVerifyImportAppendSubmissionDto> VerifyAppendAsync(ImportSubmissionDto dto, Func<Project, Task<SheetTable>> readTableAsync)
        {
            var source = await LoadAppendSheetAsync(dto, await IsAdminAsync(getCurrentUserId()), readTableAsync);
            var plan = await BuildAppendPlanAsync(dto, source, getCurrentUserId(), GetVietnamTime());

            return new ViewVerifyImportAppendSubmissionDto
            {
                TotalDataFields = plan.NonEmptyCellCount,
                TotalAppendRowCount = plan.NewSubmissions.Count,
                TotalPageCount = plan.PageCountRowCount,
                TotalFieldCount = plan.MappedFieldCount,
                TotalSubmission = plan.ExistingSubmissionCount,
                TotalSubmissionGoogleSheet = plan.DistinctSheetKeyCount,
                FileNameOnlyMatchCount = plan.FileNameOnlyMatchCount,
                OutOfEnum = await FindOutOfEnumAsync(dto.DocumentTypeId, plan.ChangedDatas),
            };
        }

        private async Task<ViewVerifyImportBlankSubmissionDto> VerifyBlankAsync(ImportSubmissionDto dto, Func<Project, Task<SheetTable>> readTableAsync)
        {
            var source = await LoadProjectSheetAsync(dto, await IsAdminAsync(getCurrentUserId()), null, null, readTableAsync);
            var plan = await BuildBlankPlanAsync(dto, source, getCurrentUserId(), GetVietnamTime());

            return new ViewVerifyImportBlankSubmissionDto
            {
                TotalBlankCount = plan.ChangedDataCount,
                TotalFieldCount = plan.MappedFieldCount,
                ReQaCount = SubmissionImportDomainService.CountReQa(plan.ChangedCheckedSubmissions, source.Project.IsQaEnabled),
                UnmatchedRowCount = plan.UnmatchedRowCount,
                SheetRowCount = plan.SheetRowCount,
                OutOfEnum = await FindOutOfEnumAsync(dto.DocumentTypeId, plan.ChangedDatas),
            };
        }

        private async Task<ViewVerifyImportOverwriteSubmissionDto> VerifyOverwriteAsync<TDto>(TDto dto, Task<SheetTable> tableTask)
            where TDto : ImportSubmissionDto, IImportOverwriteOptions
        {
            var source = await LoadOverwriteSheetAsync(dto, await IsAdminAsync(getCurrentUserId()), tableTask);
            var plan = await BuildOverwritePlanAsync(dto, source, getCurrentUserId(), GetVietnamTime());

            return new ViewVerifyImportOverwriteSubmissionDto
            {
                TotalOverWriteCount = plan.ChangedDataCount,
                TotalSkippedChecked = plan.SkippedCheckedCount,
                ReQaCount = SubmissionImportDomainService.CountReQa(plan.ChangedCheckedSubmissions, source.Project.IsQaEnabled),
                UnmatchedRowCount = plan.UnmatchedRowCount,
                SheetRowCount = plan.SheetRowCount,
                OutOfEnum = await FindOutOfEnumAsync(dto.DocumentTypeId, plan.ChangedDatas),
            };
        }

        // Ô sắp ghi nằm ngoài danh mục của trường kiểu danh mục: chỉ báo ở bước chạy thử, không chặn import
        private async Task<List<OutOfEnumFieldDto>> FindOutOfEnumAsync(int documentTypeId, List<SubmissionData> changedDatas)
        {
            var enumFieldValues = await _documentFieldDomainService.GetEnumFieldValuesAsync(documentTypeId);
            return _mapper.Map<List<OutOfEnumFieldDto>>(SubmissionImportDomainService.FindOutOfEnumFields(changedDatas, enumFieldValues));
        }

        private async Task<ViewImportSubmissionResultDto> ImportAppendAsync(ImportSubmissionDto dto, ProjectSheetSource source, string userId, ImportAuditSource auditSource,
            ImportTaskContext? importTask)
        {
            var now = GetVietnamTime();
            return await ImportInTransactionAsync(dto, nameof(ImportAppendAsync), importTask, await IsAdminAsync(userId),
                async () =>
                {
                    var resolvedMapping = await ResolveImportMappingAsync(dto, source.Table, null, null);
                    return await BuildAppendPlanAsync(dto, source with { MappedColumns = resolvedMapping.MappedColumns }, userId, now);
                },
                async appendPlan =>
                {
                    if (!appendPlan.HasChanges)
                    {
                        return;
                    }

                    await _submissionRepository.BulkInsertSubmissionsAsync(appendPlan.NewSubmissions.Select(draft => draft.Submission).ToList());
                    await _submissionRepository.BulkInsertDatasAsync(appendPlan.NewSubmissions.SelectMany(draft => draft.AssignDatasToSubmission()).ToList());
                    AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_IMPORT_APPEND, AuditLogConstants.ACTION_TYPE_CREATE,
                        $"Import thêm mới {appendPlan.NewSubmissions.Count} hồ sơ, {appendPlan.NewDataCount} dữ liệu vào dự án {source.Project.Name}, loại văn bản Id = {dto.DocumentTypeId}"
                            + auditSource.Description,
                        null, new
                        {
                            dto.ProjectId,
                            dto.DocumentTypeId,
                            auditSource.SheetUrl,
                            auditSource.SheetName,
                            NewSubmissionCount = appendPlan.NewSubmissions.Count,
                            appendPlan.NewDataCount,
                            appendPlan.NonEmptyCellCount,
                            appendPlan.MappedFieldCount,
                            appendPlan.PageCountRowCount,
                        }, userId);
                },
                appendPlan => new ViewImportSubmissionResultDto
                {
                    Message = $"Import hoàn tất. Hồ sơ thêm mới: {appendPlan.NewSubmissions.Count}, "
                        + $"Dữ liệu thêm mới: {appendPlan.NonEmptyCellCount}, Trường đã map: {appendPlan.MappedFieldCount}"
                        + (appendPlan.PageCountRowCount > 0 ? $", Có số trang: {appendPlan.PageCountRowCount} văn bản" : String.Empty),
                    TotalDataFields = appendPlan.NonEmptyCellCount,
                });
        }

        private async Task<ViewImportSubmissionResultDto> ImportBlankAsync(ImportSubmissionDto dto, ProjectSheetSource source, string userId, ImportAuditSource auditSource,
            ImportTaskContext? importTask)
        {
            var now = GetVietnamTime();
            return await ImportInTransactionAsync(dto, nameof(ImportBlankAsync), importTask, await IsAdminAsync(userId),
                async () =>
                {
                    var resolvedMapping = await ResolveImportMappingAsync(dto, source.Table, null, null);
                    return await BuildBlankPlanAsync(dto, source with { MappedColumns = resolvedMapping.MappedColumns }, userId, now);
                },
                async blankPlan =>
                {
                    if (!blankPlan.HasChanges)
                    {
                        return;
                    }

                    await _submissionRepository.BulkUpdateDatasAsync(blankPlan.DatasToUpdate.ToList());
                    await _submissionRepository.BulkInsertDatasAsync(blankPlan.DatasToInsert.ToList());
                    await ReQaChangedCheckedAsync(source.Project, blankPlan.ChangedCheckedSubmissions, userId, now);
                    var changedCheckedAudit = SubmissionImportDomainService.BuildChangedCheckedAudit(blankPlan.ChangedCheckedSubmissions, source.Project.IsQaEnabled);
                    AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_IMPORT_BLANK, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Bổ sung {blankPlan.DatasToUpdate.Count} ô trống, thêm {blankPlan.DatasToInsert.Count} dữ liệu vào dự án {source.Project.Name}, loại văn bản Id = {dto.DocumentTypeId}"
                            + auditSource.Description,
                        null, new
                        {
                            dto.ProjectId,
                            dto.DocumentTypeId,
                            auditSource.SheetUrl,
                            auditSource.SheetName,
                            UpdatedDataCount = blankPlan.DatasToUpdate.Count,
                            NewDataCount = blankPlan.DatasToInsert.Count,
                            blankPlan.MappedFieldCount,
                            changedCheckedAudit.ReQaCount,
                            changedCheckedAudit.ChangedCheckedTotal,
                            changedCheckedAudit.ChangedChecked,
                        }, userId);
                },
                blankPlan =>
                {
                    var reQaCount = SubmissionImportDomainService.CountReQa(blankPlan.ChangedCheckedSubmissions, source.Project.IsQaEnabled);
                    return new ViewImportSubmissionResultDto
                    {
                        Message = $"Import bổ sung hoàn tất. Ô trống đã điền: {blankPlan.DatasToUpdate.Count}, "
                            + $"Dữ liệu thêm mới: {blankPlan.DatasToInsert.Count}{BuildReQaMessage(reQaCount)}",
                        TotalDataFields = blankPlan.ChangedDataCount,
                        ReQaCount = reQaCount,
                    };
                });
        }

        private async Task<ViewImportSubmissionResultDto> ImportOverwriteAsync<TDto>(TDto dto, OverwriteSheetSource source, string userId, ImportAuditSource auditSource,
            ImportTaskContext? importTask)
            where TDto : ImportSubmissionDto, IImportOverwriteOptions
        {
            var now = GetVietnamTime();
            return await ImportInTransactionAsync(dto, nameof(ImportOverwriteAsync), importTask, await IsAdminAsync(userId),
                async () =>
                {
                    var resolvedMapping = await ResolveImportMappingAsync(dto, source.Table, dto.DocumentFieldId, dto.ColumnImport);
                    return await BuildOverwritePlanAsync(dto,
                        source with { Mapping = resolvedMapping.OverwriteMapping!, ColumnImportIndex = resolvedMapping.OverwriteColumnIndex!.Value }, userId, now);
                },
                async overwritePlan =>
                {
                    if (!overwritePlan.HasChanges)
                    {
                        return;
                    }

                    await _submissionRepository.BulkUpdateDatasAsync(overwritePlan.DatasToUpdate.ToList());
                    await _submissionRepository.BulkInsertDatasAsync(overwritePlan.DatasToInsert.ToList());
                    await ReQaChangedCheckedAsync(source.Project, overwritePlan.ChangedCheckedSubmissions, userId, now);
                    var changedCheckedAudit = SubmissionImportDomainService.BuildChangedCheckedAudit(overwritePlan.ChangedCheckedSubmissions, source.Project.IsQaEnabled);
                    AddAuditLog(AuditLogConstants.ACTION_SUBMISSION_IMPORT_OVERWRITE, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Ghi đè {overwritePlan.DatasToUpdate.Count}, thêm {overwritePlan.DatasToInsert.Count} dữ liệu trường Id = {dto.DocumentFieldId} của dự án {source.Project.Name}, "
                            + $"loại văn bản Id = {dto.DocumentTypeId}{auditSource.Description}",
                        overwritePlan.Changes.Select(change => new { change.SubmissionId, change.FileName, change.DocumentFieldId, Data = change.OldData }),
                        new
                        {
                            Changes = overwritePlan.Changes.Select(change => new { change.SubmissionId, change.FileName, change.DocumentFieldId, Data = change.NewData }),
                            changedCheckedAudit.ReQaCount,
                            changedCheckedAudit.ChangedCheckedTotal,
                            changedCheckedAudit.ChangedChecked,
                        },
                        userId);
                },
                overwritePlan =>
                {
                    var reQaCount = SubmissionImportDomainService.CountReQa(overwritePlan.ChangedCheckedSubmissions, source.Project.IsQaEnabled);
                    return new ViewImportSubmissionResultDto
                    {
                        Message = $"Ghi đè hoàn tất. Đã ghi đè: {overwritePlan.DatasToUpdate.Count}, "
                            + $"Thêm mới: {overwritePlan.DatasToInsert.Count}, Bỏ qua do đã kiểm tra: {overwritePlan.SkippedCheckedCount}{BuildReQaMessage(reQaCount)}",
                        TotalDataFields = overwritePlan.ChangedDataCount,
                        ReQaCount = reQaCount,
                    };
                });
        }

        // Nối vào câu kết quả import số văn bản đã QA về Chờ QA; câu này cũng là kết quả job Excel nên FE không cần đọc riêng reQaCount
        private static string BuildReQaMessage(int reQaCount)
        {
            return reQaCount > 0 ? $", {reQaCount} văn bản về Chờ QA" : String.Empty;
        }

        // Người thao tác có vai Admin / SuperAdmin không: dự án Lưu trữ chỉ Admin được import / sửa
        private async Task<bool> IsAdminAsync(string userId)
        {
            return PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(userId));
        }

        // Kiểm sớm để báo lỗi ngay khi bấm import (handler vẫn kiểm lại vì dự án có thể đổi trong lúc chờ), rồi tạo tác vụ nền
        // với khoá theo cặp: cặp đang có import → 212
        private async Task<ViewSubmissionImportJobDto> EnqueueImportAsync(ImportSubmissionDto dto, string source, string mode, string fileName)
        {
            await _submissionDomainService.EnsureImportableProjectAsync(dto.ProjectId, await IsAdminAsync(getCurrentUserId()));
            await _submissionDomainService.EnsureDocumentTypeInProjectAsync(dto.ProjectId, dto.DocumentTypeId);
            var parameters = new SubmissionImportParametersDto
            {
                Source = source,
                Mode = mode,
                FileName = fileName,
                Request = JsonSerializer.SerializeToElement<object>(dto),
            };
            var backgroundTaskId = await _backgroundTaskService.EnqueueAsync(BackgroundTaskConst.KIND_SUBMISSION_IMPORT, dto.ProjectId, dto.DocumentTypeId,
                dto.RequestId ?? Guid.NewGuid(), parameters, String.Format(SubmissionConst.IMPORT_EXCLUSIVE_KEY_FORMAT, dto.ProjectId, dto.DocumentTypeId));

            return new ViewSubmissionImportJobDto
            {
                JobId = backgroundTaskId.ToString(),
                Status = BackgroundJobConst.STATUS_WAITING,
                FileName = fileName,
            };
        }

        private async Task<ProjectSheetSource> LoadAppendSheetAsync(ImportSubmissionDto dto, bool isAdmin, Func<Project, Task<SheetTable>> readTableAsync)
        {
            var source = await LoadProjectSheetAsync(dto, isAdmin, dto.LinkColumnImport, dto.PageCountColumn, readTableAsync);
            SubmissionImportDomainService.EnsureFileUrlsPresent(source.Table, source.Columns);
            return source;
        }

        private async Task<ProjectSheetSource> LoadProjectSheetAsync(ImportSubmissionDto dto, bool isAdmin, string? fileUrlColumn, string? pageCountColumn,
            Func<Project, Task<SheetTable>> readTableAsync)
        {
            var project = await _submissionDomainService.EnsureImportableProjectAsync(dto.ProjectId, isAdmin);
            await _submissionDomainService.EnsureDocumentTypeInProjectAsync(dto.ProjectId, dto.DocumentTypeId);
            var table = await readTableAsync(project);
            SubmissionImportDomainService.EnsureHasData(table);
            table = table with { Headers = SubmissionImportDomainService.ApplyStartColumn(table.Headers, dto.StartColumn) };

            var columns = ResolveSheetColumns(table, dto, fileUrlColumn, pageCountColumn);
            var resolvedMapping = await ResolveImportMappingAsync(dto, table, null, null);
            return new ProjectSheetSource(project, table, columns, resolvedMapping.MappedColumns);
        }

        private async Task<OverwriteSheetSource> LoadOverwriteSheetAsync<TDto>(TDto dto, bool isAdmin, Task<SheetTable> tableTask)
            where TDto : ImportSubmissionDto, IImportOverwriteOptions
        {
            var project = await _submissionDomainService.EnsureImportableProjectAsync(dto.ProjectId, isAdmin);
            await _submissionDomainService.EnsureDocumentTypeInProjectAsync(dto.ProjectId, dto.DocumentTypeId);
            await _submissionDomainService.EnsureDocumentFieldInProjectAsync(dto.ProjectId, dto.DocumentTypeId, dto.DocumentFieldId);
            var table = await tableTask;
            SubmissionImportDomainService.EnsureHasData(table);
            table = table with { Headers = SubmissionImportDomainService.ApplyStartColumn(table.Headers, dto.StartColumn) };

            var columns = ResolveSheetColumns(table, dto, null, null);
            var resolvedMapping = await ResolveImportMappingAsync(dto, table, dto.DocumentFieldId, dto.ColumnImport);
            return new OverwriteSheetSource(project, table, columns, resolvedMapping.OverwriteMapping!, resolvedMapping.OverwriteColumnIndex!.Value);
        }

        // Đọc cấu hình ghép hiện tại của cặp, dựng cột đã ghép trên bảng sheet và kiểm ghép đủ trường; ghi đè kèm cột ghi đè + dòng ghép của trường.
        // Gọi lúc load (chạy thử, báo lỗi sớm) và gọi lại sau LockImportAsync để import dùng đúng ghép vừa lưu
        private async Task<ResolvedImportMapping> ResolveImportMappingAsync(ImportSubmissionDto dto, SheetTable table, int? overwriteDocumentFieldId,
            string? overwriteColumnImport)
        {
            var mappings = await _submissionDomainService.GetImportMappingsAsync(dto.ProjectId, dto.DocumentTypeId);
            var mappedColumns = SubmissionImportDomainService.ResolveMappedColumns(table.Headers, mappings);
            var fields = await _submissionDomainService.GetDocumentFieldsAsync(dto.DocumentTypeId);
            SubmissionImportDomainService.EnsureAllFieldsMapped(fields, mappings, mappedColumns);
            if (!overwriteDocumentFieldId.HasValue)
            {
                return new ResolvedImportMapping(mappedColumns, null, null);
            }

            var overwriteMapping = mappings.FirstOrDefault(mapping => mapping.DocumentFieldId == overwriteDocumentFieldId.Value)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentFieldNotInProject);
            var overwriteColumnIndex = SubmissionImportDomainService.ResolveOverwriteColumn(table.Headers, mappedColumns, fields,
                overwriteDocumentFieldId.Value, overwriteColumnImport ?? String.Empty);
            return new ResolvedImportMapping(mappedColumns, overwriteMapping, overwriteColumnIndex);
        }

        // Kiểm link import trước khi đọc, chạy tuần tự (không lẫn với query song song): thiếu link → 400, Sheet của dự án khác → 202
        private async Task EnsureImportGoogleSheetAsync(int projectId, string url)
        {
            if (String.IsNullOrWhiteSpace(url))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chưa nhập link Google Sheet");
            }

            await _projectDomainService.EnsureGoogleSheetNotUsedByOtherProjectAsync(_googleSheetExternal.ExtractSpreadsheetId(url), projectId);
        }

        // Đọc đúng sheet người dùng chọn trên link gửi lên (không phụ thuộc Sheet gắn với dự án); thiếu tên sheet → 400
        private Task<SheetTable> ReadImportGoogleSheetAsync(string url, string sheetName)
        {
            if (String.IsNullOrWhiteSpace(sheetName))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chưa chọn sheet");
            }

            return _dataReaderExternal.ReadTableAsync(url, sheetName);
        }

        // Đổi kết quả ghép trường của domain sang DTO trả FE
        private static List<ViewImportFieldMappingDto> ToImportFieldMappingDtos(List<ImportFieldHeaderMatch> matches)
        {
            return matches
                .Select(match => new ViewImportFieldMappingDto
                {
                    DocumentFieldId = match.DocumentFieldId,
                    Name = match.Name,
                    FieldImport = match.FieldImport,
                    MatchedHeader = match.MatchedHeader,
                    MatchedColumnIndex = match.MatchedColumnIndex,
                })
                .ToList();
        }

        // Nguồn ghi audit của lượt import Google Sheet: link + tên sheet
        private static ImportAuditSource ToGoogleAuditSource(string url, string sheetName)
        {
            return new ImportAuditSource($" từ Google Sheet {sheetName}", url, sheetName);
        }

        private static ImportAuditSource ToExcelAuditSource(ImportExcelSubmissionDto dto)
        {
            return new ImportAuditSource($" từ file Excel {SubmissionImportDomainService.GetExcelFileName(dto.FileKey)}, sheet {dto.SheetName}", null, dto.SheetName);
        }

        // Nhận userId thay vì getCurrentUserId() để job import chạy nền (không có HttpContext) dùng chung đường kiểm này.
        private async Task<SheetTable> ReadImportExcelTableAsync(ImportExcelSubmissionDto dto, string userId)
        {
            SubmissionImportDomainService.EnsureExcelFileOwnedBy(dto.FileKey, userId);
            var table = await _excelReaderExternal.ReadTableAsync(dto.FileKey, dto.SheetName);
            SubmissionImportDomainService.EnsureExcelRowLimit(table);
            return table;
        }

        private static SubmissionImportColumns ResolveSheetColumns(SheetTable table, ImportSubmissionDto dto, string? fileUrlColumn,
            string? pageCountColumn)
        {
            var columns = SubmissionImportDomainService.ResolveColumns(table.Headers, dto.FileColumnImport, dto.ProfileRange, dto.Box, fileUrlColumn,
                pageCountColumn);
            SubmissionImportDomainService.EnsureNoDuplicateKeys(table, columns);
            return columns;
        }

        private async Task<AppendImportPlan> BuildAppendPlanAsync(ImportSubmissionDto dto, ProjectSheetSource source, string? importedBy, DateTime importedDate)
        {
            var snapshots = await _submissionRepository.GetSnapshotsAsync(dto.ProjectId, dto.DocumentTypeId);
            return SubmissionImportDomainService.BuildAppendPlan(source.Table, source.Columns, source.MappedColumns, snapshots,
                dto.ProjectId, dto.DocumentTypeId, importedBy, importedDate);
        }

        private async Task<BlankImportPlan> BuildBlankPlanAsync(ImportSubmissionDto dto, ProjectSheetSource source, string? importedBy, DateTime importedDate)
        {
            var snapshots = await _submissionRepository.GetSnapshotsAsync(dto.ProjectId, dto.DocumentTypeId);
            var documentFieldIds = source.MappedColumns.Select(column => column.DocumentFieldId).ToList();
            var existingDatas = await _submissionRepository.GetDatasAsync(dto.ProjectId, dto.DocumentTypeId, documentFieldIds);
            return SubmissionImportDomainService.BuildBlankPlan(source.Table, source.Columns, source.MappedColumns, snapshots, existingDatas,
                dto.ProjectId, dto.DocumentTypeId, importedBy, importedDate);
        }

        private async Task<OverwriteImportPlan> BuildOverwritePlanAsync<TDto>(TDto dto, OverwriteSheetSource source, string? importedBy, DateTime importedDate)
            where TDto : ImportSubmissionDto, IImportOverwriteOptions
        {
            var snapshots = await _submissionRepository.GetSnapshotsAsync(dto.ProjectId, dto.DocumentTypeId);
            var existingDatas = await _submissionRepository.GetDatasAsync(dto.ProjectId, dto.DocumentTypeId, [dto.DocumentFieldId]);
            return SubmissionImportDomainService.BuildOverwritePlan(source.Table, source.Columns, source.ColumnImportIndex, source.Mapping, snapshots,
                existingDatas, dto.OverwriteChecked, importedBy, importedDate);
        }

        // Văn bản đã QA bị import đổi ô về Chờ QA rồi vào đợt QA như sửa tay (Task 77.1, 77.2); dự án không QA thì giữ nguyên
        private async Task ReQaChangedCheckedAsync(Project project, List<ChangedCheckedSubmission> changedCheckedSubmissions, string userId, DateTime now)
        {
            var reQaSubmissionIds = SubmissionImportDomainService.GetReQaSubmissionIds(changedCheckedSubmissions, project.IsQaEnabled);
            if (reQaSubmissionIds.Count == 0)
            {
                return;
            }

            var submissions = await _submissionRepository.GetByIdsForUpdateAsync(reQaSubmissionIds);
            foreach (var submission in submissions)
            {
                submission.ResetQaAfterImport(userId, now);
            }
            await _submissionAssignmentService.AssignReimportedToQaAsync(submissions, userId, now);
        }

        // Khoá cặp, dựng kế hoạch, ghi và dựng kết quả trong một transaction. Chạy trong tác vụ nền thì chốt Thành công ngay trước Commit:
        // tác vụ đã bị watchdog chốt Lỗi thì Rollback cả import, nên thử lại không bao giờ ghi đôi
        private async Task<ViewImportSubmissionResultDto> ImportInTransactionAsync<TPlan>(ImportSubmissionDto dto, string methodName, ImportTaskContext? importTask, bool isAdmin,
            Func<Task<TPlan>> buildPlanAsync, Func<TPlan, Task> savePlanAsync, Func<TPlan, ViewImportSubmissionResultDto> buildResult)
            where TPlan : IImportPlan
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Route đồng bộ không chen ngang cặp đang có import nền (đang chờ / chạy / chờ thử lại vẫn giữ khoá cặp); kiểm trước khoá để báo 212 ngay, không chờ hết giờ khoá
                if (importTask == null)
                {
                    var runningTaskId = await _backgroundTaskRepository.FindIdByExclusiveKeyAsync(
                        String.Format(SubmissionConst.IMPORT_EXCLUSIVE_KEY_FORMAT, dto.ProjectId, dto.DocumentTypeId));
                    if (runningTaskId != null)
                    {
                        throw new UserFriendlyException(ErrorCodes.CoreErrorBackgroundTaskRunning, String.Format(BackgroundTaskConst.RUNNING_MESSAGE_FORMAT, runningTaskId));
                    }
                }
                await _submissionDomainService.LockImportAsync(dto.ProjectId, dto.DocumentTypeId);
                await _submissionDomainService.EnsureImportableProjectLockedAsync(dto.ProjectId, isAdmin);
                var plan = await buildPlanAsync();
                if (importTask != null)
                {
                    await importTask.Progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_PLAN_BUILT,
                        String.Format(SubmissionConst.IMPORT_PROGRESS_PLAN_BUILT_TEXT_FORMAT, plan.ChangedSubmissionCount));
                }
                await savePlanAsync(plan);
                await _unitOfWork.SaveChangesAsync();
                var result = buildResult(plan);

                // Báo tiến độ trước khi chốt: sau câu chốt dòng tác vụ bị khoá tới Commit, lần báo tiến độ (DbContext khác) sẽ phải chờ
                if (importTask != null)
                {
                    await importTask.Progress.ReportAsync(SubmissionConst.IMPORT_PROGRESS_WRITTEN,
                        String.Format(SubmissionConst.IMPORT_PROGRESS_WRITTEN_TEXT_FORMAT, plan.ChangedSubmissionCount));
                    await _backgroundTaskService.SucceedInTransactionAsync(importTask.BackgroundTaskId, result);
                }
                await transaction.CommitAsync();
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{methodName}, projectId={dto.ProjectId}, documentTypeId={dto.DocumentTypeId}");
                await transaction.RollbackAsync();
                throw;
            }
        }

        private (DateTime FromDate, DateTime ToDate) NormalizeQaStatsDateRange(DateTime? fromDate, DateTime? toDate)
        {
            return SubmissionDomainService.NormalizeStatsDateRange(fromDate, toDate, GetVietnamTime());
        }

        // Đủ điều kiện thì tự vào nghiệm thu + audit tự động trong transaction của Check / ReviewQa / Delete; trả true để người gọi báo sau Commit
        // Dự án có QA và đã bật chấm mẫu
        private async Task<bool> IsQaSamplingProjectAsync(Project project)
        {
            return project.IsQaEnabled && (await _qaAssignmentDomainService.GetConfigOrDefaultAsync(project.Id)).IsEnabled;
        }

        // Phiếu chấm mẫu bị trả: người nhập rà lại xong hết (mọi văn bản còn thuộc phiếu đã kiểm) thì bốc mẫu vòng sau theo cấu hình hiện tại, QA giữ nguyên
        private async Task<SampleReadyDto?> TryStartNextSampleRoundAsync(QaTicket ticket, string currentUserId, DateTime now)
        {
            var source = await _submissionAssignmentService.FindSampleSourceAsync(ticket.DataTicketId!.Value);
            if (source == null || source.Documents.Count == 0 || source.Documents.Any(document => document.StatusCheck != SubmissionConst.CHECKED))
            {
                return null;
            }
            var round = await _qaAssignmentDomainService.StartSampleRoundAsync(ticket, source.Documents.Select(document => document.SubmissionId).ToList(),
                currentUserId, now);
            if (round.SkippedSubmissionIds.Count > 0)
            {
                _logger.LogWarning($"{nameof(TryStartNextSampleRoundAsync)}, ticketId={ticket.Id}, bỏ văn bản đang có người giữ QA ở phiếu khác: {string.Join(",", round.SkippedSubmissionIds)}");
            }
            AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_NEW_ROUND, AuditLogConstants.ACTION_TYPE_UPDATE,
                $"Bốc lại mẫu phiếu QA #{ticket.Id} vòng {ticket.Round}: {round.SampleSize}/{round.DocumentCount} văn bản, ngưỡng {round.FailThreshold} sai",
                new { ticket.Id, Status = QaAssignmentConst.TICKET_STATUS_REJECTED },
                new { ticket.Id, ticket.Status, ticket.Round, ticket.SampleSize, ticket.MaxFailed, ticket.Seed, ticket.SamplePercent, ticket.ThresholdPercent });
            await _unitOfWork.SaveChangesAsync();
            return new SampleReadyDto
            {
                QaTicketId = ticket.Id,
                ProjectId = ticket.ProjectId,
                DocumentTypeId = ticket.DocumentTypeId,
                QaUserId = ticket.QaUserId,
                EntryUserId = source.EntryUserId,
                EntryUserName = (await _userRepository.FindByIdAsync(source.EntryUserId))?.FullName,
                DocumentCount = ticket.DocumentCount,
                IsNextRound = true,
            };
        }

        // Cập nhật phiếu chấm mẫu sau một lượt chấm; chốt ĐẠT: văn bản ngoài mẫu đã kiểm, chưa QA tự đạt (lượt tự đạt tính tiền công cho QA của phiếu);
        // chốt TRƯỢT: mọi văn bản của phiếu về Trả lại (mẫu sai giữ lý do riêng), +1 lần trả trừ mẫu sai, quá lần thì về pool. Trả tin cần báo sau commit
        private async Task<NotifyRequestDto?> ConcludeSampleTicketAsync(QaTicket ticket, Project project, string currentUserId, DateTime now)
        {
            var result = await _qaAssignmentDomainService.EvaluateSampleTicketAsync(ticket, currentUserId, now);
            await _unitOfWork.SaveChangesAsync();
            if (result == null)
            {
                return null;
            }
            var source = await _submissionAssignmentService.FindSampleSourceAsync(ticket.DataTicketId!.Value)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketNotFound);
            var entryUserName = (await _userRepository.FindByIdAsync(source.EntryUserId))?.FullName;
            var sourceIds = source.Documents.Select(document => document.SubmissionId).ToHashSet();

            if (result == QaAssignmentConst.TICKET_STATUS_PASSED)
            {
                await _qaAssignmentDomainService.RemoveHoldersOutsideAsync(ticket, sourceIds, currentUserId, now);
                var passedSampleCount = ticket.SampleSize - ticket.FailedCount;
                var description = string.Format(QaAssignmentConst.AUTO_PASS_DESCRIPTION_FORMAT, ticket.Id, passedSampleCount, ticket.SampleSize);
                var notSampleIds = (await _qaAssignmentDomainService.GetNotSampleIdsAsync(ticket)).Where(sourceIds.Contains).Order().ToList();
                var autoPassedCount = 0;
                foreach (var idChunk in notSampleIds.Chunk(QaAssignmentConst.UPDATE_CHUNK_SIZE))
                {
                    foreach (var outsideSample in await _submissionRepository.GetByIdsForUpdateAsync(idChunk.ToList()))
                    {
                        if (outsideSample.StatusCheck != SubmissionConst.CHECKED || outsideSample.StatusQa != SubmissionConst.QA_NOT_REVIEWED)
                        {
                            continue;
                        }
                        _submissionRepository.AddQaLog(outsideSample.AutoPassQa(ticket.QaUserId, description, currentUserId, now));
                        autoPassedCount++;
                    }
                    await _unitOfWork.SaveChangesAsync();
                }
                await _submissionAssignmentService.TryMarkDataTicketDoneAsync(ticket.DataTicketId.Value, now);
                AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_CONCLUDE, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Phiếu QA #{ticket.Id} chấm mẫu ĐẠT ({passedSampleCount}/{ticket.SampleSize} mẫu đạt) của dự án {project.Name}, tự đạt {autoPassedCount} văn bản ngoài mẫu",
                    new { ticket.Id, Status = QaAssignmentConst.TICKET_STATUS_ACTIVE },
                    new { ticket.Id, ticket.Status, ticket.ReviewedCount, ticket.FailedCount, AutoPassedCount = autoPassedCount, ticket.ConcludedDate });
                await _unitOfWork.SaveChangesAsync();
                return QaSampleNotification.Concluded(ticket.ProjectId, ticket.DocumentTypeId, source.EntryUserId, entryUserName, true,
                    ticket.DocumentCount, ticket.SampleSize, [], currentUserId);
            }

            var failedSampleIds = await _qaAssignmentDomainService.GetFailedSampleIdsAsync(ticket);
            var reason = string.Format(QaAssignmentConst.SAMPLE_REJECT_REASON_FORMAT, ticket.Id, ticket.FailedCount, ticket.SampleSize, ticket.ThresholdPercent);
            foreach (var idChunk in sourceIds.Order().Chunk(QaAssignmentConst.UPDATE_CHUNK_SIZE))
            {
                foreach (var returnedSubmission in await _submissionRepository.GetByIdsForUpdateAsync(idChunk.ToList()))
                {
                    returnedSubmission.ReturnBySampleTicket(reason, currentUserId, now);
                }
                await _unitOfWork.SaveChangesAsync();
            }
            var releasedIds = await _submissionAssignmentService.ReturnSampleTicketAsync(ticket.DataTicketId.Value, failedSampleIds, currentUserId, now);
            var keptIds = sourceIds.Except(releasedIds).ToHashSet();
            await _qaAssignmentDomainService.RemoveHoldersOutsideAsync(ticket, keptIds, currentUserId, now);
            AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_CONCLUDE, AuditLogConstants.ACTION_TYPE_UPDATE,
                $"Phiếu QA #{ticket.Id} chấm mẫu TRƯỢT ({ticket.FailedCount}/{ticket.SampleSize} mẫu sai, ngưỡng {ticket.FailThreshold}) của dự án {project.Name}, trả {sourceIds.Count} văn bản cho người nhập, {releasedIds.Count} văn bản về pool",
                new { ticket.Id, Status = QaAssignmentConst.TICKET_STATUS_ACTIVE },
                new { ticket.Id, ticket.Status, ticket.ReviewedCount, ticket.FailedCount, ticket.RejectedCount, FailedSubmissionIds = failedSampleIds, ReleasedSubmissionIds = releasedIds });
            // Lưu xoá dòng QA trước: huỷ phiếu xoá thẳng dòng QA trong DB, dòng còn chờ xoá trong EF sẽ lệch số dòng khi lưu
            await _unitOfWork.SaveChangesAsync();
            if (keptIds.Count == 0)
            {
                await _qaAssignmentDomainService.CancelTicketAsync(ticket, currentUserId, now);
                AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_CANCEL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Huỷ phiếu QA #{ticket.Id}: {QaAssignmentConst.CANCEL_REASON_EMPTY}",
                    new { ticket.Id, Status = QaAssignmentConst.TICKET_STATUS_REJECTED }, new { ticket.Id, ticket.Status });
            }
            await _unitOfWork.SaveChangesAsync();
            return QaSampleNotification.Concluded(ticket.ProjectId, ticket.DocumentTypeId, source.EntryUserId, entryUserName, false,
                sourceIds.Count, ticket.SampleSize, failedSampleIds, currentUserId);
        }

        private async Task<bool> TryStartAcceptanceAutomaticallyAsync(Project project, string currentUserId, DateTime now)
        {
            var oldProjectStatus = project.Status;
            if (!await _projectDomainService.TryStartAcceptanceAsync(project, currentUserId, now))
            {
                return false;
            }

            var summary = await _projectQuery.FindAcceptanceSummary(project.Id);
            AddAuditLog(AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_START, AuditLogConstants.ACTION_TYPE_UPDATE, $"Tự động bắt đầu nghiệm thu dự án {project.Name}",
                new { ProjectId = project.Id, Status = oldProjectStatus },
                new { ProjectId = project.Id, project.Status, IsForced = false, IsAutomatic = true, Reason = (string?)null, Summary = summary.Total });
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        // Báo Leader dự án và Admin rằng dự án vừa tự vào nghiệm thu; không gửi người thực hiện nên câu ghi "Tự động" và người bấm vẫn nhận
        private async Task NotifyAcceptanceStartedAutomaticallyAsync(int projectId)
        {
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_ACCEPTANCE_STARTED,
                ProjectId = projectId,
                MemberRoles = [RoleConstants.ROLE_LEADER],
                IncludeAdmins = true,
            });
        }

        private record ProjectSheetSource(Project Project, SheetTable Table, SubmissionImportColumns Columns, List<MappedImportColumn> MappedColumns);

        private record OverwriteSheetSource(Project Project, SheetTable Table, SubmissionImportColumns Columns, ProjectDocumentTypeDocumentField Mapping,
            int ColumnImportIndex);

        private record ResolvedImportMapping(List<MappedImportColumn> MappedColumns, ProjectDocumentTypeDocumentField? OverwriteMapping, int? OverwriteColumnIndex);

        private record ImportAuditSource(string Description, string? SheetUrl, string? SheetName);
    }
}
