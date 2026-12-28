using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.Projects.Repositories;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Mail;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.domain.Module.Construction.Projects.Services
{
    public class ProjectDomainService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly ISubmissionRepository _submissionRepository;

        public ProjectDomainService(IProjectRepository projectRepository, ISubmissionRepository submissionRepository)
        {
            _projectRepository = projectRepository;
            _submissionRepository = submissionRepository;
        }

        public async Task EnsureUniqueNameAsync(string name, int? excludedId = null)
        {
            if (await _projectRepository.ExistsByNameAsync(name, excludedId))
            {
                throw new UserFriendlyException(ErrorCodes.Found, "Tên dự án đã tồn tại");
            }
        }

        // Sheet đồng bộ của dự án là nguồn import nên chặn ghi đè bằng xuất, kể cả dự án đang xuất
        public async Task EnsureGoogleSheetNotUsedByProjectAsync(string spreadsheetId)
        {
            if (await _projectRepository.ExistsGoogleSheetInProjectAsync(spreadsheetId))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorInvalidDataSource, "Google Sheet đang là Sheet đồng bộ của một dự án, không dùng để xuất");
            }
        }

        // Sheet đồng bộ của dự án khác không được đọc để nhập vào dự án này; Sheet của chính dự án vẫn dùng được
        public async Task EnsureGoogleSheetNotUsedByOtherProjectAsync(string spreadsheetId, int projectId)
        {
            if (await _projectRepository.ExistsGoogleSheetInOtherProjectAsync(spreadsheetId, projectId))
            {
                throw new UserFriendlyException(ErrorCodes.CoreErrorInvalidDataSource, "Google Sheet đang là Sheet đồng bộ của dự án khác, không dùng để nhập");
            }
        }

        public static void EnsureHasDocumentTypes(List<int> documentTypeIds)
        {
            if (documentTypeIds.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chọn ít nhất 1 metadata");
            }
        }

        // Khoá import từng cặp sắp gỡ (đang import → 310) rồi mới đếm văn bản, để import không chen thêm văn bản sau lúc đếm
        public async Task EnsureDocumentTypesRemovableAsync(int projectId, List<int> removedDocumentTypeIds)
        {
            if (removedDocumentTypeIds.Count == 0)
            {
                return;
            }
            foreach (var documentTypeId in removedDocumentTypeIds.Order())
            {
                await _submissionRepository.LockImportAsync(projectId, documentTypeId);
            }
            var documentTypeNames = await _projectRepository.GetDocumentTypeNamesHavingSubmissionsAsync(projectId, removedDocumentTypeIds);
            if (documentTypeNames.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorDocumentTypeHasSubmissions,
                    $"Metadata đã có văn bản trong dự án, không gỡ được: {string.Join(", ", documentTypeNames)}");
            }
        }

        // DB đọc snapshot (RCSI): QA song song 2 văn bản cuối sẽ cùng thấy văn bản kia chưa đạt nên phải khoá dự án trước khi đếm
        // để request sau chờ request trước commit; UPDATE có điều kiện để chỉ 1 request chuyển
        // Dự án phải tồn tại và đang nghiệm thu / đã xong mới đưa vào lô ký số
        public async Task<Project> EnsureSignableProjectAsync(int projectId)
        {
            var project = await _projectRepository.FindByIdAsNoTrackingAsync(projectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            project.EnsureSignable();
            return project;
        }

        // Khoá dòng dự án tới hết transaction, cùng khoá với bắt đầu nghiệm thu, để các lần tạo lô ký cùng dự án xếp hàng
        public Task LockProjectAsync(int projectId)
        {
            return _projectRepository.LockAsync(projectId);
        }

        public async Task<bool> TryStartAcceptanceAsync(Project project, string? modifiedBy, DateTime modifiedDate)
        {
            if (!ProjectConst.ACCEPTANCE_START_STATUSES.Contains(project.Status))
            {
                return false;
            }
            await _projectRepository.LockAsync(project.Id);
            if (!(await _projectRepository.CountAcceptanceBlockersAsync(project.Id, project.IsQaEnabled)).IsReady)
            {
                return false;
            }
            if (await _projectRepository.TryStartAcceptanceAsync(project.Id) == 0)
            {
                return false;
            }
            project.StartAcceptance(modifiedBy, modifiedDate);
            return true;
        }

        public static int CalculateDeadlineDaysLeft(DateTime endedAt, DateTime today)
        {
            return (endedAt.Date - today.Date).Days;
        }

        public static int? ClassifyDeadline(Project project, DateTime today, int warningDays)
        {
            if (!project.EndedAt.HasValue)
            {
                return null;
            }

            var daysLeft = CalculateDeadlineDaysLeft(project.EndedAt.Value, today);
            if (project.Status == ProjectConst.ACCEPTING && daysLeft < 0)
            {
                return ProjectDeadlineConst.NOTIFICATION_ACCEPTING_OVERDUE;
            }
            if (project.Status == ProjectConst.EXPIRED || daysLeft < 0)
            {
                return ProjectDeadlineConst.NOTIFICATION_EXPIRED;
            }
            return daysLeft <= warningDays ? ProjectDeadlineConst.NOTIFICATION_WARNING : null;
        }

        // Mốc thông báo hạn trong ứng dụng: còn đúng số ngày báo trước, vừa chuyển hết hạn, hoặc ngày đầu quá hạn khi đang nghiệm thu
        public static int? ClassifyDeadlineMilestone(Project project, DateTime today, int warningDays, bool isJustExpired)
        {
            if (isJustExpired)
            {
                return ProjectDeadlineConst.NOTIFICATION_EXPIRED;
            }
            if (!project.EndedAt.HasValue)
            {
                return null;
            }

            var daysLeft = CalculateDeadlineDaysLeft(project.EndedAt.Value, today);
            if (project.Status == ProjectConst.ACCEPTING && daysLeft == ProjectDeadlineConst.ACCEPTING_OVERDUE_MILESTONE_DAYS_LEFT)
            {
                return ProjectDeadlineConst.NOTIFICATION_ACCEPTING_OVERDUE;
            }
            if ((project.Status == ProjectConst.DOING || project.Status == ProjectConst.ACCEPTING) && daysLeft == warningDays)
            {
                return ProjectDeadlineConst.NOTIFICATION_WARNING;
            }
            return null;
        }

        public static ProjectDeadlineSettings ResolveDeadlineSettings(Dictionary<string, string> configValues)
        {
            var defaultedConfigNames = new List<string>();

            var warningDays = ProjectConst.DEFAULT_DEADLINE_WARNING_DAYS;
            if (configValues.TryGetValue(ProjectConfigConst.DEADLINE_WARNING_DAYS, out var warningDaysValue)
                && int.TryParse(warningDaysValue, out var parsedWarningDays) && parsedWarningDays >= 0)
            {
                warningDays = parsedWarningDays;
            }
            else
            {
                defaultedConfigNames.Add(ProjectConfigConst.DEADLINE_WARNING_DAYS);
            }

            var isMailEnabled = true;
            if (configValues.TryGetValue(ProjectConfigConst.DEADLINE_MAIL_ENABLED, out var mailEnabledValue)
                && bool.TryParse(mailEnabledValue, out var parsedMailEnabled))
            {
                isMailEnabled = parsedMailEnabled;
            }
            else
            {
                defaultedConfigNames.Add(ProjectConfigConst.DEADLINE_MAIL_ENABLED);
            }

            return new ProjectDeadlineSettings(warningDays, isMailEnabled, defaultedConfigNames);
        }

        public static string BuildDeadlineMailSubject(int notificationType, string projectName)
        {
            var subject = notificationType switch
            {
                ProjectDeadlineConst.NOTIFICATION_EXPIRED => MailTemplateConstants.SUBJECT_PROJECT_EXPIRED,
                ProjectDeadlineConst.NOTIFICATION_ACCEPTING_OVERDUE => MailTemplateConstants.SUBJECT_PROJECT_ACCEPTING_OVERDUE,
                _ => MailTemplateConstants.SUBJECT_PROJECT_DEADLINE_WARNING,
            };
            return string.Format(subject, projectName);
        }

        // Đã gửi được, hôm nay đã thử, hoặc đã lỗi đủ số lần thì không gửi nữa
        public static bool IsDeadlineMailClosed(bool isSent, int attemptCount, DateTime? lastAttemptDate, DateTime today)
        {
            return isSent || attemptCount >= ProjectDeadlineConst.MAX_MAIL_ATTEMPTS || lastAttemptDate >= today;
        }

        public static string BuildDeadlineSentKey(int projectId, int notificationType, DateTime endedAt, string toAddress)
        {
            return $"{projectId}|{notificationType}|{endedAt:yyyyMMdd}|{toAddress.Trim().ToLowerInvariant()}";
        }

        // Admin / SuperAdmin thao tác mọi dự án; người khác chỉ dự án mình là Leader đang hoạt động (ít nhất một loại văn bản)
        public async Task EnsureCanAcceptAsync(int projectId, string userId, bool isAdmin)
        {
            if (isAdmin)
            {
                return;
            }
            await EnsureNotArchivedForMemberAsync(projectId);
            if (!await _projectRepository.IsActiveLeaderAsync(projectId, userId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotManaged);
            }
        }

        // Dự án Lưu trữ chỉ Admin thấy: người không phải Admin nhận 303 như dự án không tồn tại
        private async Task EnsureNotArchivedForMemberAsync(int projectId)
        {
            if ((await _projectRepository.FindByIdAsNoTrackingAsync(projectId))?.Status == ProjectConst.ARCHIVED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            }
        }

        // Người ngoài dự án nhận 303 như dự án không tồn tại để không lộ dự án có tồn tại; trả true khi là người xem tổng (Admin / Leader)
        public async Task<bool> EnsureViewableAsync(int projectId, string userId, bool isAdmin)
        {
            if (isAdmin)
            {
                return true;
            }
            await EnsureNotArchivedForMemberAsync(projectId);
            var memberRoles = await _projectRepository.GetMemberRolesAsync(projectId, userId);
            if (memberRoles.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            }
            return memberRoles.Contains(RoleConstants.ROLE_LEADER);
        }

        // Admin, Leader đang hoạt động của dự án hoặc thành viên đang hoạt động của cặp; người khác nhận 303 như dự án không tồn tại
        public async Task EnsurePairViewableAsync(int projectId, int documentTypeId, string userId, bool isAdmin)
        {
            if (isAdmin)
            {
                return;
            }
            await EnsureNotArchivedForMemberAsync(projectId);
            if (await _projectRepository.IsActiveLeaderAsync(projectId, userId)
                || await _projectRepository.IsActivePairMemberAsync(projectId, documentTypeId, userId))
            {
                return;
            }
            throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
        }

        public static void EnsureCanReopen(bool isAdmin)
        {
            if (!isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chỉ Admin được trả dự án về đang triển khai");
            }
        }

        public static void EnsureCanExpireAccepting(bool isAdmin)
        {
            if (!isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chỉ Admin được chuyển dự án sang Hết hạn");
            }
        }

        public static void EnsureCanDeleteWithDependents(bool isAdmin)
        {
            if (!isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chỉ Admin được xoá dự án kèm dữ liệu");
            }
        }

        public static void EnsureCanReleaseStorage(bool isAdmin)
        {
            if (!isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, ProjectStorageReleaseConst.ADMIN_ONLY_MESSAGE);
            }
        }

        // Phân loại một link của dự án khi giải phóng kho. File của dự án không dùng chung với dự án khác nên chỉ xét văn bản trong dự án:
        // còn văn bản chưa ký cùng link thì bỏ qua (dùng chung), link ngoài kho thì bỏ qua, link đã đánh dấu thì không làm lại
        public static int ClassifyStorageLink(ProjectStorageLinkState link, bool isInStorage)
        {
            if (link.SignedCount == 0)
            {
                return ProjectStorageReleaseConst.LINK_UNSIGNED;
            }
            if (link.ReleasedCount > 0)
            {
                return ProjectStorageReleaseConst.LINK_RELEASED;
            }
            if (!isInStorage)
            {
                return ProjectStorageReleaseConst.LINK_EXTERNAL;
            }
            if (link.SignedCount < link.SubmissionCount)
            {
                return ProjectStorageReleaseConst.LINK_SHARED;
            }
            return ProjectStorageReleaseConst.LINK_RELEASABLE;
        }

        // Dự án chưa có văn bản thì chặn hẳn, kể cả Admin; đủ điều kiện thì bỏ qua cờ isForced; chưa đủ thì chỉ Admin được cho phép.
        // Lý do luôn tuỳ chọn (bắt đầu và hoàn tất); trả lý do đã trim để ghi audit
        public static string? EnsureAcceptanceAllowed(ProjectAcceptanceBlockers blockers, bool isForced, bool isAdmin, string? reason)
        {
            if (blockers.TotalCount == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotReadyForAcceptance, "Dự án chưa có văn bản nào");
            }
            if (!blockers.IsReady && !isForced)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotReadyForAcceptance, blockers.IsQaEnabled
                    ? $"Còn {blockers.NotCheckedCount} văn bản chưa kiểm, {blockers.NotPassedCount} văn bản chưa QA đạt"
                    : $"Còn {blockers.NotCheckedCount} văn bản chưa kiểm");
            }
            if (!blockers.IsReady && !isAdmin)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chỉ Admin được cho phép khi chưa đủ điều kiện");
            }
            return NormalizeOptionalAcceptanceReason(reason);
        }

        private static string? NormalizeOptionalAcceptanceReason(string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return null;
            }
            var trimmedReason = reason.Trim();
            if (trimmedReason.Length > ProjectConst.ACCEPTANCE_REASON_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Lý do tối đa {ProjectConst.ACCEPTANCE_REASON_MAX} ký tự");
            }
            return trimmedReason;
        }

        public static string NormalizeAcceptanceReason(string? reason)
        {
            var trimmedReason = reason?.Trim() ?? string.Empty;
            if (trimmedReason.Length < ProjectConst.ACCEPTANCE_REASON_MIN || trimmedReason.Length > ProjectConst.ACCEPTANCE_REASON_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Lý do phải từ {ProjectConst.ACCEPTANCE_REASON_MIN} đến {ProjectConst.ACCEPTANCE_REASON_MAX} ký tự");
            }
            return trimmedReason;
        }

        // Dự án mở lại từ nghiệm thu thì cấu hình trường theo trường hiện tại (Id → cờ Tính tiền): dòng của trường đã xoá bị xoá mềm,
        // dòng còn lại lấy cờ của trường
        public static ProjectDocumentFieldSync SyncDocumentFields(List<ProjectDocumentTypeDocumentField> projectDocumentFields,
            Dictionary<int, bool> isChargeableByFieldId, string? syncedBy, DateTime syncedDate)
        {
            var removedCount = 0;
            var changedCount = 0;
            foreach (var projectDocumentField in projectDocumentFields)
            {
                if (!isChargeableByFieldId.TryGetValue(projectDocumentField.DocumentFieldId, out var isChargeable))
                {
                    projectDocumentField.Delete(syncedBy, syncedDate);
                    removedCount++;
                }
                else if (projectDocumentField.ChangeChargeable(isChargeable, syncedBy, syncedDate))
                {
                    changedCount++;
                }
            }
            return new ProjectDocumentFieldSync(removedCount, changedCount);
        }
    }

    public record ProjectDocumentFieldSync(int RemovedCount, int ChangedCount);

    // Một link PDF (FileUrlS3Object) của dự án: số văn bản chưa xoá dùng link, số đã ký, số đã giải phóng file gốc
    public record ProjectStorageLinkState(string FileUrl, int SubmissionCount, int SignedCount, int ReleasedCount);

    public record ProjectDeadlineSettings(int WarningDays, bool IsMailEnabled, List<string> DefaultedConfigNames);

    // NotChecked = chưa CHECKED (gồm trả lại); NotPassed = đã CHECKED nhưng chưa QA đạt, bỏ qua khi dự án không QA;
    // tính mọi văn bản chưa xoá của dự án
    public record ProjectAcceptanceBlockers(int NotCheckedCount, int NotPassedCount, int TotalCount, bool IsQaEnabled)
    {
        public bool IsReady => TotalCount > 0 && NotCheckedCount == 0 && (!IsQaEnabled || NotPassedCount == 0);
    }
}
