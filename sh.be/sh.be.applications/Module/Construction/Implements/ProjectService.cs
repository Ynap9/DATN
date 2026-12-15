using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Dtos.DataReader;
using sh.be.applications.Base.Interfaces.External.DataReader;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Construction.Dtos.Project;
using sh.be.applications.Module.Construction.Interfaces.Queries;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.DocumentFields.Repositories;
using sh.be.domain.Module.Construction.DocumentTypes.Services;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Core.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Construction.Implements
{
    public class ProjectService : BaseService, IProjectService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IDocumentFieldRepository _documentFieldRepository;
        private readonly IProjectQuery _projectQuery;
        private readonly ProjectDomainService _projectDomainService;
        private readonly DocumentTypeDomainService _documentTypeDomainService;
        private readonly IProjectConfigService _projectConfigService;
        private readonly IGoogleSheetExternal _googleSheetExternal;
        private readonly IRoleRepository _roleRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPdfExternal _pdfExternal;
        private readonly INotificationService _notificationService;

        public ProjectService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<ProjectService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IProjectRepository projectRepository, IDocumentFieldRepository documentFieldRepository, IProjectQuery projectQuery, ProjectDomainService projectDomainService,
            DocumentTypeDomainService documentTypeDomainService, IProjectConfigService projectConfigService, IGoogleSheetExternal googleSheetExternal,
            IRoleRepository roleRepository, IUserRepository userRepository, IPdfExternal pdfExternal, INotificationService notificationService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _roleRepository = roleRepository;
            _userRepository = userRepository;
            _pdfExternal = pdfExternal;
            _projectRepository = projectRepository;
            _documentFieldRepository = documentFieldRepository;
            _projectQuery = projectQuery;
            _projectDomainService = projectDomainService;
            _documentTypeDomainService = documentTypeDomainService;
            _projectConfigService = projectConfigService;
            _googleSheetExternal = googleSheetExternal;
            _notificationService = notificationService;
        }

        // Danh sách dự án theo phạm vi người gọi: Admin / SuperAdmin mọi dự án, còn lại dự án mình được phân
        public async Task<List<GetListProjectDto>> GetList()
        {
            _logger.LogInformation($"{nameof(GetList)}");
            var currentUserId = getCurrentUserId();
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            return await _projectQuery.GetList(currentUserId, isAdmin);
        }

        // Dropdown dự án theo phạm vi người gọi: Admin / SuperAdmin mọi dự án, còn lại dự án mình được phân
        public async Task<List<GetListProjectDropDownDto>> GetProjectDropDown()
        {
            _logger.LogInformation($"{nameof(GetProjectDropDown)}");
            var currentUserId = getCurrentUserId();
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            return await _projectQuery.GetProjectDropDown(currentUserId, isAdmin);
        }

        // Paging cặp (dự án, loại văn bản) theo phạm vi người gọi: Admin / SuperAdmin mọi cặp, còn lại cặp mình là thành viên
        public async Task<BaseResponsePagingDto<GetListProjectPairDto>> FindPaging(FindPagingProjectDto dto)
        {
            _logger.LogInformation($"{nameof(FindPaging)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            return await _projectQuery.FindPaging(dto, currentUserId, isAdmin);
        }

        // Chi tiết dự án theo phạm vi người gọi: ngoài dự án → 303; vai trò người gọi ở từng loại văn bản; Data / QA ẩn link, kèm tiến trình của bản thân
        public async Task<FindProjectByIdDto> FindById(int id)
        {
            _logger.LogInformation($"{nameof(FindById)}, id={id}");
            var currentUserId = getCurrentUserId();
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            var isTotalViewer = await _projectDomainService.EnsureViewableAsync(id, currentUserId, isAdmin);

            var project = await _projectQuery.FindById(id)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.DocumentTypeIds = await _projectRepository.GetDocumentTypeIdsAsync(id);
            project.ViewerRoles = await _projectQuery.FindViewerRoles(id, currentUserId, isAdmin);
            if (!isTotalViewer)
            {
                project.UrlGoogleSheetSync = null;
                project.MyProgresses = await _projectQuery.FindMyProgresses(id, currentUserId);
            }
            return project;
        }

        // Xem tổng hợp nghiệm thu: người ngoài dự án → 303, Admin / Leader / Data / QA của dự án xem đủ như nhau;
        // đủ điều kiện theo cờ QA của dự án, quyền cho phép khi chưa đủ, lần chuyển gần nhất
        public async Task<ViewProjectAcceptanceDto> FindAcceptance(int id)
        {
            _logger.LogInformation($"{nameof(FindAcceptance)}, id={id}");
            var project = await _projectRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var currentUserId = getCurrentUserId();
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            await _projectDomainService.EnsureViewableAsync(id, currentUserId, isAdmin);
            var blockers = await _projectRepository.CountAcceptanceBlockersAsync(id, project.IsQaEnabled);

            var acceptance = await _projectQuery.FindAcceptanceSummary(id);
            acceptance.ProjectName = project.Name;
            acceptance.Status = project.Status;
            acceptance.IsReady = blockers.IsReady;
            acceptance.CanForce = isAdmin;
            acceptance.LastTransition = await _projectQuery.FindLastAcceptanceTransition(id);
            return acceptance;
        }

        // Chuyển dự án sang nghiệm thu khi đủ điều kiện theo cờ QA, hoặc Admin cho phép khi chưa đủ; lý do tuỳ chọn
        public async Task<ViewProjectAcceptanceDto> StartAcceptance(int id, TransitionAcceptanceProjectDto dto)
        {
            _logger.LogInformation($"{nameof(StartAcceptance)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Khoá dòng Project rồi mới đọc trạng thái: import đang ghi văn bản thì chờ import commit (Task 77.6)
                await _projectRepository.LockAsync(id);
                var project = await _projectRepository.FindByIdAsync(id)
                    ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
                var currentUserId = getCurrentUserId();
                var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
                await _projectDomainService.EnsureCanAcceptAsync(id, currentUserId, isAdmin);
                var now = GetVietnamTime();
                var oldStatus = project.Status;

                project.StartAcceptance(currentUserId, now);
                var blockers = await _projectRepository.CountAcceptanceBlockersAsync(id, project.IsQaEnabled);
                var reason = ProjectDomainService.EnsureAcceptanceAllowed(blockers, dto.IsForced, isAdmin, dto.Reason);
                var summary = await _projectQuery.FindAcceptanceSummary(id);

                _projectRepository.Update(project);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_START, AuditLogConstants.ACTION_TYPE_UPDATE, $"Bắt đầu nghiệm thu dự án {project.Name}",
                    new { ProjectId = id, Status = oldStatus },
                    new { ProjectId = id, project.Status, IsForced = !blockers.IsReady, IsAutomatic = false, Reason = reason, Summary = summary.Total });
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                await NotifyAcceptanceChangedAsync(NotificationConst.TYPE_ACCEPTANCE_STARTED, id, currentUserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(StartAcceptance)}, id={id}");
                await transaction.RollbackAsync();
                throw;
            }

            return await FindAcceptance(id);
        }

        // Hoàn tất nghiệm thu khi đủ điều kiện theo cờ QA, hoặc Admin cho phép khi chưa đủ; lý do tuỳ chọn
        public async Task<ViewProjectAcceptanceDto> FinishAcceptance(int id, TransitionAcceptanceProjectDto dto)
        {
            _logger.LogInformation($"{nameof(FinishAcceptance)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Khoá dòng Project rồi mới đọc trạng thái: import đang ghi văn bản thì chờ import commit (Task 77.6)
                await _projectRepository.LockAsync(id);
                var project = await _projectRepository.FindByIdAsync(id)
                    ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
                var currentUserId = getCurrentUserId();
                var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
                await _projectDomainService.EnsureCanAcceptAsync(id, currentUserId, isAdmin);
                var now = GetVietnamTime();
                var oldStatus = project.Status;

                project.FinishAcceptance(currentUserId, now);
                var blockers = await _projectRepository.CountAcceptanceBlockersAsync(id, project.IsQaEnabled);
                var reason = ProjectDomainService.EnsureAcceptanceAllowed(blockers, dto.IsForced, isAdmin, dto.Reason);
                var summary = await _projectQuery.FindAcceptanceSummary(id);

                _projectRepository.Update(project);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_FINISH, AuditLogConstants.ACTION_TYPE_UPDATE, $"Hoàn tất nghiệm thu dự án {project.Name}",
                    new { ProjectId = id, Status = oldStatus },
                    new { ProjectId = id, project.Status, IsForced = !blockers.IsReady, IsAutomatic = false, Reason = reason, Summary = summary.Total });
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                await NotifyAcceptanceChangedAsync(NotificationConst.TYPE_ACCEPTANCE_DONE, id, currentUserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(FinishAcceptance)}, id={id}");
                await transaction.RollbackAsync();
                throw;
            }

            return await FindAcceptance(id);
        }

        // Admin trả dự án đang nghiệm thu về đang triển khai; cấu hình trường theo trường hiện tại và bù trường còn thiếu
        public async Task<ViewProjectAcceptanceDto> ReopenAcceptance(int id, ReopenAcceptanceProjectDto dto)
        {
            _logger.LogInformation($"{nameof(ReopenAcceptance)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            // Bù trường đọc trường theo loại đang gắn nên khoá loại văn bản trước dự án như luồng tạo trường
            var lockedDocumentTypeIds = await _projectRepository.GetDocumentTypeIdsAsync(id);
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _documentTypeDomainService.LockAllAsync(lockedDocumentTypeIds);
                // Khoá dòng Project rồi mới đọc trạng thái: import đang ghi văn bản thì chờ import commit
                await _projectRepository.LockAsync(id);
                var project = await _projectRepository.FindByIdAsync(id)
                    ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
                DocumentTypeDomainService.EnsureAllLocked(lockedDocumentTypeIds, await _projectRepository.GetDocumentTypeIdsAsync(id));
                var currentUserId = getCurrentUserId();
                ProjectDomainService.EnsureCanReopen(PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId)));
                var now = GetVietnamTime();
                var oldStatus = project.Status;

                project.ReopenFromAcceptance(currentUserId, now);
                var reason = ProjectDomainService.NormalizeAcceptanceReason(dto.Reason);
                var summary = await _projectQuery.FindAcceptanceSummary(id);
                var fieldSync = await SyncDocumentFieldsAsync(id, currentUserId, now);
                var addedFieldCount = await AddMissingDocumentFieldsAsync(id, [], currentUserId, now);

                _projectRepository.Update(project);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_REOPEN, AuditLogConstants.ACTION_TYPE_UPDATE, $"Trả dự án {project.Name} về đang triển khai",
                    new { ProjectId = id, Status = oldStatus },
                    new { ProjectId = id, project.Status, IsForced = false, IsAutomatic = false, Reason = reason, Summary = summary.Total,
                        RemovedFieldCount = fieldSync.RemovedCount, ChangedFieldCount = fieldSync.ChangedCount, AddedFieldCount = addedFieldCount });
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                await NotifyAcceptanceChangedAsync(NotificationConst.TYPE_ACCEPTANCE_REOPENED, id, currentUserId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ReopenAcceptance)}, id={id}");
                await transaction.RollbackAsync();
                throw;
            }

            return await FindAcceptance(id);
        }

        // Dự án mở lại từ nghiệm thu (trả về đang triển khai / chuyển Hết hạn): cấu hình trường theo trường hiện tại, trả số dòng bỏ và số dòng đổi cờ
        private async Task<ProjectDocumentFieldSync> SyncDocumentFieldsAsync(int projectId, string userId, DateTime now)
        {
            var projectDocumentFields = await _projectRepository.GetDocumentFieldsAsync(projectId);
            var documentFields = await _documentFieldRepository.GetByDocumentTypeIdsAsync(await _projectRepository.GetDocumentTypeIdsAsync(projectId));
            return ProjectDomainService.SyncDocumentFields(projectDocumentFields, documentFields.ToDictionary(f => f.Id, f => f.IsChargeable), userId, now);
        }

        // Trường tạo khi dự án đang nghiệm thu không vào cấu hình dự án; mở lại nghiệm thu hoặc gia hạn thì bổ sung các trường đang có mà dự án còn thiếu, nối cuối thứ tự import, bỏ qua loại sắp gỡ
        private async Task<int> AddMissingDocumentFieldsAsync(int projectId, IReadOnlyCollection<int> skippedDocumentTypeIds, string userId, DateTime now)
        {
            var configuredFields = (await _projectRepository.GetDocumentFieldsAsync(projectId)).Select(pf => (pf.DocumentTypeId, pf.DocumentFieldId)).ToHashSet();
            var addedFields = new List<ProjectDocumentTypeDocumentField>();
            var projectDocumentTypes = (await _projectRepository.GetDocumentTypesAsync(projectId))
                .Where(pd => !skippedDocumentTypeIds.Contains(pd.DocumentTypeId));
            foreach (var projectDocumentType in projectDocumentTypes)
            {
                var missingFields = (await _documentFieldRepository.GetByDocumentTypeIdAsync(projectDocumentType.DocumentTypeId))
                    .Where(field => !configuredFields.Contains((field.DocumentTypeId, field.Id)))
                    .ToList();
                if (missingFields.Count == 0)
                {
                    continue;
                }
                var lastOrderFieldImport = (await _projectRepository.GetLastOrderFieldImportsAsync(projectDocumentType.DocumentTypeId)).GetValueOrDefault(projectId);
                addedFields.AddRange(projectDocumentType.AppendDocumentFields(missingFields, lastOrderFieldImport, userId, now));
            }
            _projectRepository.AddDocumentFields(addedFields);
            return addedFields.Count;
        }

        // Admin chuyển dự án đang nghiệm thu đã quá ngày kết thúc sang Hết hạn; lý do bắt buộc, như trả về đang triển khai; cấu hình trường theo trường hiện tại và bù trường thiếu
        public async Task<ViewProjectAcceptanceDto> ExpireAcceptance(int id, ExpireAcceptanceProjectDto dto)
        {
            _logger.LogInformation($"{nameof(ExpireAcceptance)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            // Bù trường đọc trường theo loại đang gắn nên khoá loại văn bản trước dự án như luồng tạo trường
            var lockedDocumentTypeIds = await _projectRepository.GetDocumentTypeIdsAsync(id);
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _documentTypeDomainService.LockAllAsync(lockedDocumentTypeIds);
                // Khoá dòng Project rồi mới đọc trạng thái: import đang ghi văn bản thì chờ import commit
                await _projectRepository.LockAsync(id);
                var project = await _projectRepository.FindByIdAsync(id)
                    ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
                DocumentTypeDomainService.EnsureAllLocked(lockedDocumentTypeIds, await _projectRepository.GetDocumentTypeIdsAsync(id));
                var currentUserId = getCurrentUserId();
                ProjectDomainService.EnsureCanExpireAccepting(PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId)));
                var now = GetVietnamTime();
                var oldStatus = project.Status;

                project.ExpireAccepting(now, currentUserId, now);
                var reason = ProjectDomainService.NormalizeAcceptanceReason(dto.Reason);
                var fieldSync = await SyncDocumentFieldsAsync(id, currentUserId, now);
                var addedFieldCount = await AddMissingDocumentFieldsAsync(id, [], currentUserId, now);

                _projectRepository.Update(project);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_EXPIRE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Chuyển dự án {project.Name} đang nghiệm thu sang hết hạn (ngày kết thúc {project.EndedAt:dd/MM/yyyy})",
                    new { ProjectId = id, Status = oldStatus },
                    new { ProjectId = id, project.Status, IsForced = false, IsAutomatic = false, Reason = reason,
                        RemovedFieldCount = fieldSync.RemovedCount, ChangedFieldCount = fieldSync.ChangedCount, AddedFieldCount = addedFieldCount });
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(ExpireAcceptance)}, id={id}");
                await transaction.RollbackAsync();
                throw;
            }

            return await FindAcceptance(id);
        }

        // Xuất PDF biên bản nghiệm thu (số liệu theo loại văn bản + các lần chuyển trạng thái) cho Admin / Leader dự án; không lưu file, không audit
        public async Task<ExportFileDto> ExportAcceptanceReport(int id)
        {
            _logger.LogInformation($"{nameof(ExportAcceptanceReport)}, id={id}");
            var project = await _projectRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var currentUserId = getCurrentUserId();
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId));
            await _projectDomainService.EnsureViewableAsync(id, currentUserId, isAdmin);
            await _projectDomainService.EnsureCanAcceptAsync(id, currentUserId, isAdmin);
            project.EnsureAcceptanceReportable();

            var summary = await _projectQuery.FindAcceptanceSummary(id);
            var filledFieldCounts = await _projectQuery.FindAcceptanceFilledFieldCounts(id);
            var transitions = await _projectQuery.FindAcceptanceTransitions(id);
            var exporter = await _userRepository.FindByIdAsync(currentUserId);
            var now = GetVietnamTime();

            var documentTypeHeaders = new List<string> { "Loại văn bản", "Số văn bản", "Đã kiểm", "Số ô có dữ liệu" };
            if (project.IsQaEnabled)
            {
                documentTypeHeaders.AddRange(["QA đạt", "QA không đạt", "Tỷ lệ QA đạt (%)"]);
            }
            List<string> ToDocumentTypeCells(string name, GetListProjectAcceptanceSummaryDto row, int filledFieldCount)
            {
                var cells = new List<string> { name, row.TotalSubmissions.ToString(), row.TotalChecked.ToString(), filledFieldCount.ToString() };
                if (project.IsQaEnabled)
                {
                    cells.AddRange([row.TotalQaPassed.ToString(), row.TotalQaFailed.ToString(), row.QaPassedPercent.ToString("0.0")]);
                }
                return cells;
            }
            var documentTypeRows = summary.DocumentTypes
                .Select(row => ToDocumentTypeCells(row.IsRemoved ? $"{row.DocumentTypeName} (đã gỡ)" : row.DocumentTypeName ?? String.Empty, row,
                    filledFieldCounts.GetValueOrDefault(row.DocumentTypeId!.Value)))
                .ToList();
            documentTypeRows.Add(ToDocumentTypeCells("Tổng", summary.Total,
                summary.DocumentTypes.Sum(row => filledFieldCounts.GetValueOrDefault(row.DocumentTypeId!.Value))));

            // Cách chuyển: tự động trước, trả về đang triển khai và chuyển Hết hạn luôn do Admin, còn lại theo cờ cho phép khi chưa đủ
            var transitionRows = transitions
                .Select(transition => new List<string>
                {
                    transition.CreatedDate.ToString("dd/MM/yyyy HH:mm"),
                    transition.Action,
                    transition.IsAutomatic ? "Hệ thống" : !String.IsNullOrWhiteSpace(transition.FullName) ? transition.FullName : transition.UserName ?? "—",
                    transition.IsAutomatic ? "Tự động"
                        : transition.Action == AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_REOPEN ? "Admin trả về"
                        : transition.Action == AuditLogConstants.ACTION_PROJECT_ACCEPTANCE_EXPIRE ? "Admin chuyển Hết hạn"
                        : transition.IsForced ? "Admin cho phép khi chưa đủ"
                        : "Đủ điều kiện",
                    String.IsNullOrWhiteSpace(transition.Reason) ? "—" : transition.Reason,
                })
                .ToList();

            var report = new PdfReportDto
            {
                Title = $"BIÊN BẢN NGHIỆM THU DỰ ÁN\n{project.Name}",
                InfoLines =
                [
                    $"Thời gian dự án: {project.StartedAt?.ToString("dd/MM/yyyy") ?? "—"} – {project.EndedAt?.ToString("dd/MM/yyyy") ?? "—"}",
                    $"Trạng thái: {(project.Status == ProjectConst.ARCHIVED ? ProjectStorageReleaseConst.ARCHIVED_STATUS_NAME : project.Status == ProjectConst.DONE ? "Đã xong" : "Đang nghiệm thu")}",
                    $"Dự án có QA: {(project.IsQaEnabled ? "Có" : "Không")}",
                    $"Thời điểm xuất: {now:dd/MM/yyyy HH:mm}",
                    $"Người xuất: {(!String.IsNullOrWhiteSpace(exporter?.FullName) ? exporter.FullName : exporter?.UserName ?? currentUserId)}",
                ],
                Tables =
                [
                    new PdfReportTableDto { Heading = "Số liệu theo loại văn bản", Headers = documentTypeHeaders, Rows = documentTypeRows },
                    new PdfReportTableDto
                    {
                        Heading = "Các lần chuyển trạng thái nghiệm thu",
                        Headers = ["Thời điểm", "Hành động", "Người", "Cách chuyển", "Lý do"],
                        Rows = transitionRows,
                    },
                ],
            };
            return _pdfExternal.CreateReport($"BienBanNghiemThu_{project.Name}_{now:yyyyMMddHHmm}", report);
        }

        // Tạo dự án kèm cờ có / không QA (chỉ đặt lúc tạo), gán loại văn bản và tạo Google Sheet đồng bộ khi được chọn
        public async Task<FindProjectByIdDto> Create(CreateProjectDto dto)
        {
            _logger.LogInformation($"{nameof(Create)}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            await _projectDomainService.EnsureUniqueNameAsync(dto.Name);

            var documentTypeIds = dto.DocumentTypeIds.Distinct().ToList();
            ProjectDomainService.EnsureHasDocumentTypes(documentTypeIds);
            await _documentTypeDomainService.EnsureAllExistAsync(documentTypeIds);

            var project = Project.Create(dto.Name, dto.StartedAt, dto.EndedAt, dto.IsQaEnabled, currentUserId, now);
            // Không tạo Sheet thì không cần kết nối Google; UrlGoogleSheetSync giữ rỗng
            SpreadsheetAccountDto? account = null;
            CreatedSpreadsheetDto? spreadsheet = null;
            if (dto.IsGoogleSheetEnabled)
            {
                account = await _projectConfigService.GetSpreadsheetAccount();
                spreadsheet = await _googleSheetExternal.CreateSpreadsheetAsync(account, project.Name, project.GoogleSheetName);
            }

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Khoá loại văn bản trước khi gắn: trường đang tạo song song commit xong thì mới đọc trường, dự án không sót cấu hình trường mới
                await _documentTypeDomainService.LockAllAsync(documentTypeIds);
                if (spreadsheet != null)
                {
                    project.LinkGoogleSheet(spreadsheet.Url);
                }
                _projectRepository.Add(project);
                await _unitOfWork.SaveChangesAsync();

                await AddDocumentTypesAsync(project, documentTypeIds, currentUserId, now);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_CREATE, AuditLogConstants.ACTION_TYPE_CREATE, $"Tạo dự án {project.Name}",
                    null, ToAuditData(project, documentTypeIds));
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Create)}, spreadsheetId={spreadsheet?.SpreadsheetId}");
                await transaction.RollbackAsync();
                if (account != null && spreadsheet != null)
                {
                    await _googleSheetExternal.TryDeleteSpreadsheetAsync(account, spreadsheet.SpreadsheetId);
                }
                throw;
            }

            var data = _mapper.Map<FindProjectByIdDto>(project);
            data.DocumentTypeIds = documentTypeIds;
            return data;
        }

        // Sửa tên, ngày, trạng thái và danh sách metadata (gỡ khi chưa có văn bản, gắn lại thì khôi phục cấu hình cũ), đổi tên Google Sheet nếu có
        public async Task Update(int id, UpdateProjectDto dto)
        {
            _logger.LogInformation($"{nameof(Update)}, id={id}, dto={JsonSerializer.Serialize(dto)}");
            var project = await _projectRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var oldName = project.Name;

            await _projectDomainService.EnsureUniqueNameAsync(dto.Name, id);
            var documentTypeIds = dto.DocumentTypeIds.Distinct().ToList();
            ProjectDomainService.EnsureHasDocumentTypes(documentTypeIds);
            await _documentTypeDomainService.EnsureAllExistAsync(documentTypeIds);
            // Đọc loại đang gắn trước khi khoá để khoá loại văn bản trước dự án; đọc lại sau khoá mà lệch thì báo bấm lại thay vì khoá sai thứ tự
            var lockedDocumentTypeIds = documentTypeIds.Union(await _projectRepository.GetDocumentTypeIdsAsync(id)).ToList();

            // Đổi tên Google Sheet trước transaction để không giữ khoá dự án qua lượt gọi Google; lỗi về sau thì đổi lại tên cũ
            SpreadsheetAccountDto? renamedAccount = null;
            if (dto.Name != oldName && project.HasGoogleSheet())
            {
                renamedAccount = await _projectConfigService.GetSpreadsheetAccount();
                await _googleSheetExternal.RenameSpreadsheetAsync(renamedAccount, project.UrlGoogleSheetSync, dto.Name);
            }

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _documentTypeDomainService.LockAllAsync(lockedDocumentTypeIds);
                // Khoá dòng Project rồi nạp lại bản đã đọc ở trên: dự án vừa vào nghiệm thu / đổi trạng thái thì luật chuyển trạng thái xét trên bản mới và từ chối form cũ
                await _projectRepository.LockAsync(id);
                await _projectRepository.ReloadAsync(project);
                var oldDocumentTypeIds = await _projectRepository.GetDocumentTypeIdsAsync(id);
                DocumentTypeDomainService.EnsureAllLocked(lockedDocumentTypeIds, oldDocumentTypeIds);
                var oldData = ToAuditData(project, oldDocumentTypeIds);
                var oldStatus = project.Status;
                var removedDocumentTypeIds = oldDocumentTypeIds.Except(documentTypeIds).ToList();
                var addedDocumentTypeIds = documentTypeIds.Except(oldDocumentTypeIds).ToList();
                project.EnsureDocumentTypesChangeable(removedDocumentTypeIds, addedDocumentTypeIds,
                    PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId)));
                project.Update(dto.Name, dto.StartedAt, dto.EndedAt, dto.Status, currentUserId, now);

                _projectRepository.Update(project);
                // Gia hạn bù trường tạo lúc dự án đang nghiệm thu; chạy trước khi gỡ / gắn loại nên chỉ bù cho loại dự án vẫn giữ
                var addedFieldCount = project.IsExtendedFrom(oldStatus) ? await AddMissingDocumentFieldsAsync(id, removedDocumentTypeIds, currentUserId, now) : 0;
                await _projectDomainService.EnsureDocumentTypesRemovableAsync(id, removedDocumentTypeIds);
                await _projectRepository.DeleteDocumentFieldsAsync(id, removedDocumentTypeIds, currentUserId, now);
                await _projectRepository.DeleteDocumentTypesAsync(id, removedDocumentTypeIds, currentUserId, now);

                // Loại từng gỡ khỏi dự án thì khôi phục dòng cũ cùng cấu hình trường, loại chưa từng gắn thì gắn mới
                var restoredDocumentTypes = await _projectRepository.GetDeletedDocumentTypesAsync(id, addedDocumentTypeIds);
                var restoredDocumentTypeIds = restoredDocumentTypes.Select(pd => pd.DocumentTypeId).ToList();
                var oldDocumentFields = await _projectRepository.GetDeletedDocumentFieldsAsync(id, restoredDocumentTypeIds);
                var documentFields = await _documentFieldRepository.GetByDocumentTypeIdsAsync(restoredDocumentTypeIds);
                foreach (var restoredDocumentType in restoredDocumentTypes)
                {
                    restoredDocumentType.Restore(currentUserId, now);
                    _projectRepository.AddDocumentFields(restoredDocumentType.RestoreDocumentFields(oldDocumentFields, documentFields, currentUserId, now));
                }
                await AddDocumentTypesAsync(project, addedDocumentTypeIds.Except(restoredDocumentTypeIds).ToList(), currentUserId, now);
                var addedFieldNote = addedFieldCount > 0 ? $"; bổ sung {addedFieldCount} trường còn thiếu" : string.Empty;
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, $"Cập nhật dự án {project.Name}{addedFieldNote}",
                    oldData, ToAuditData(project, documentTypeIds, addedFieldCount));
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Update)}, id={id}, oldName={oldName}");
                await transaction.RollbackAsync();
                if (renamedAccount != null)
                {
                    await _googleSheetExternal.TryRenameSpreadsheetAsync(renamedAccount, project.UrlGoogleSheetSync, oldName);
                }
                throw;
            }
        }

        // Admin xoá mềm dự án ở mọi trạng thái kèm mọi dữ liệu phụ thuộc, cùng một mốc xoá; có Google Sheet thì đổi tên sau commit, lỗi chỉ ghi log
        public async Task DeleteCascade(int id)
        {
            _logger.LogInformation($"{nameof(DeleteCascade)}, id={id}");
            var currentUserId = getCurrentUserId();
            ProjectDomainService.EnsureCanDeleteWithDependents(PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(currentUserId)));
            var now = GetVietnamTime();

            // Khoá rồi mới đọc: hai lần xoá cùng lúc thì lần sau thấy dự án đã xoá (303), không ghi đè mốc xoá
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            await _projectRepository.LockAsync(id);
            var project = await _projectRepository.FindByIdAsync(id)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var documentTypeIds = await _projectRepository.GetDocumentTypeIdsAsync(id);
            try
            {
                var deletedCounts = await _projectRepository.SoftDeleteDependentsAsync(id, currentUserId, now);
                project.Delete(currentUserId, now);
                _projectRepository.Update(project);
                AddAuditLog(AuditLogConstants.ACTION_PROJECT_DELETE, AuditLogConstants.ACTION_TYPE_DELETE, $"Xóa dự án {project.Name} kèm dữ liệu phụ thuộc",
                    ToAuditData(project, documentTypeIds), new { DeletedDate = now, DeletedCounts = deletedCounts });
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(DeleteCascade)}, id={id}");
                await transaction.RollbackAsync();
                throw;
            }

            if (!project.HasGoogleSheet())
            {
                return;
            }
            try
            {
                var account = await _projectConfigService.GetSpreadsheetAccount();
                if (!await _googleSheetExternal.TryRenameSpreadsheetAsync(account, project.UrlGoogleSheetSync, $"{project.Name} (đã xoá)"))
                {
                    _logger.LogWarning($"{nameof(DeleteCascade)}, id={id}, không đổi tên được Google Sheet {project.UrlGoogleSheetSync}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(DeleteCascade)}, id={id}, không đổi tên được Google Sheet {project.UrlGoogleSheetSync}");
            }
        }

        // Báo Leader dự án và Admin khi trạng thái nghiệm thu được đổi bằng tay, trừ chính người bấm
        private async Task NotifyAcceptanceChangedAsync(string type, int projectId, string actorUserId)
        {
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = type,
                ProjectId = projectId,
                MemberRoles = [RoleConstants.ROLE_LEADER],
                IncludeAdmins = true,
                ActorUserId = actorUserId,
                ExcludeActor = true,
            });
        }

        private async Task AddDocumentTypesAsync(Project project, List<int> documentTypeIds, string? assignedBy, DateTime assignedDate)
        {
            var projectDocumentTypes = project.AssignDocumentTypes(documentTypeIds, assignedBy, assignedDate);
            var documentFields = await _documentFieldRepository.GetByDocumentTypeIdsAsync(documentTypeIds);

            _projectRepository.AddDocumentTypes(projectDocumentTypes);
            _projectRepository.AddDocumentFields(projectDocumentTypes.SelectMany(pd => pd.AssignDocumentFields(documentFields, assignedBy, assignedDate)));
        }

        // Dữ liệu audit của dự án; AddedFieldCount chỉ có ở lần sửa (số trường bù khi gia hạn, Task 78.1)
        private static object ToAuditData(Project project, IEnumerable<int> documentTypeIds, int? addedFieldCount = null)
        {
            return new
            {
                project.Id,
                project.Name,
                project.StartedAt,
                project.EndedAt,
                project.Status,
                project.IsQaEnabled,
                project.UrlGoogleSheetSync,
                project.GoogleSheetName,
                DocumentTypeIds = documentTypeIds,
                AddedFieldCount = addedFieldCount,
            };
        }
    }
}
