using sh.be.domain.Module.Auth.Entities;
using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Repositories;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace sh.be.domain.Module.Construction.QaAssignments.Services
{
    public class QaAssignmentDomainService
    {
        private readonly IQaSamplingConfigRepository _qaSamplingConfigRepository;
        private readonly IQaReviewerModeRepository _qaReviewerModeRepository;
        private readonly IQaTicketRepository _qaTicketRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;

        public QaAssignmentDomainService(IQaSamplingConfigRepository qaSamplingConfigRepository, IQaReviewerModeRepository qaReviewerModeRepository,
            IQaTicketRepository qaTicketRepository, IUserRepository userRepository, IRoleRepository roleRepository)
        {
            _qaSamplingConfigRepository = qaSamplingConfigRepository;
            _qaReviewerModeRepository = qaReviewerModeRepository;
            _qaTicketRepository = qaTicketRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
        }

        public static (int SampleSize, int MaxFailed) CalculateSampleSize(int documentCount, int sampleSize, decimal thresholdPercent)
        {
            var actualSampleSize = Math.Min(sampleSize, documentCount);
            return (actualSampleSize, (int)Math.Floor(actualSampleSize * thresholdPercent / 100));
        }

        public static void ValidateStrategy(string strategyCode, string? paramsJson)
        {
            if (!Regex.IsMatch(strategyCode, QaAssignmentConst.STRATEGY_CODE_PATTERN))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Mã thuật toán chỉ gồm chữ in hoa, số, dấu \"_\" và tối đa {QaAssignmentConst.STRATEGY_CODE_MAX_LENGTH} ký tự");
            }
            if (paramsJson == null)
            {
                return;
            }
            if (paramsJson.Length > QaAssignmentConst.STRATEGY_PARAMS_MAX_LENGTH)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest,
                    $"Tham số thuật toán tối đa {QaAssignmentConst.STRATEGY_PARAMS_MAX_LENGTH} ký tự");
            }

            bool isObject;
            try
            {
                using var document = JsonDocument.Parse(paramsJson);
                isObject = document.RootElement.ValueKind == JsonValueKind.Object;
            }
            catch (JsonException)
            {
                isObject = false;
            }
            if (!isObject)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Tham số thuật toán phải là một JSON object");
            }
        }

        // Tạm chặn đặt chế độ chấm mẫu tới khi làm Task 18C → 349
        public static void EnsureReviewerModeSupported(string mode)
        {
            if (mode == QaAssignmentConst.MODE_SAMPLE)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSampleNotSupported);
            }
        }

        public async Task<QaSamplingConfig> GetConfigOrDefaultAsync(int projectId)
        {
            return await _qaSamplingConfigRepository.FindByProjectAsync(projectId) ?? QaSamplingConfig.Default(projectId);
        }

        public async Task<string> GetModeAsync(int projectId, string userId)
        {
            var reviewerMode = await _qaReviewerModeRepository.FindAsync(projectId, userId);
            return reviewerMode?.Mode ?? QaAssignmentConst.MODE_FULL;
        }

        public async Task EnsureAssignableModeAsync(int projectId, string qaUserId)
        {
            if (await GetModeAsync(projectId, qaUserId) == QaAssignmentConst.MODE_SAMPLE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chưa hỗ trợ giao phiếu chế độ SAMPLE");
            }
        }

        public async Task<AppUser> EnsureQaReviewerAsync(string userId)
        {
            var user = await _userRepository.FindByIdAsync(userId)
                ?? throw new UserFriendlyException(ErrorCodes.AuthErrorUserNotFound);
            var roleNames = await _roleRepository.GetRoleNamesByUserIdAsync(user.Id);
            if (!roleNames.Contains(RoleConstants.ROLE_QA))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Người dùng không có vai trò QA");
            }
            return user;
        }

        public async Task EnsureQaMemberAsync(QaAccess access, string currentUserId, int projectId, int documentTypeId, string qaUserId)
        {
            var member = await _qaTicketRepository.FindActiveQaMemberAsync(projectId, documentTypeId, qaUserId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaReviewerNotMember);
            if (!access.IsAdmin && member.ManagedByUserId != currentUserId)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaReviewerNotManaged);
            }
        }

        public async Task<QaAccess> GetAccessAsync(string userId)
        {
            var isAdmin = PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(userId));
            List<(int ProjectId, int DocumentTypeId)> managedPairs = isAdmin ? [] : await _qaTicketRepository.GetLeaderPairsAsync(userId);
            return new QaAccess(isAdmin, managedPairs.ToHashSet());
        }

        public void EnsureManagesPair(QaAccess access, int projectId, int documentTypeId)
        {
            if (!access.IsAdmin && !access.ManagedPairs.Contains((projectId, documentTypeId)))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotManaged);
            }
        }

        public bool CanSeeTicket(QaAccess access, QaTicket ticket, string userId)
        {
            return access.IsAdmin || ticket.IsAssignedTo(userId) || access.ManagedPairs.Contains((ticket.ProjectId, ticket.DocumentTypeId));
        }

        public async Task<QaTicket> EnsureVisibleTicketAsync(int ticketId, string userId)
        {
            return await EnsureVisibleTicketAsync(ticketId, userId, await GetAccessAsync(userId));
        }

        public async Task<QaTicket> EnsureVisibleTicketAsync(int ticketId, string userId, QaAccess access)
        {
            var ticket = await _qaTicketRepository.FindByIdAsync(ticketId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketNotFound);
            if (!CanSeeTicket(access, ticket, userId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketNotFound);
            }
            return ticket;
        }

        public async Task<QaTicket?> EnsureReviewableAsync(Submission submission, string userId, bool isAdmin)
        {
            var ticket = await _qaTicketRepository.FindBySubmissionAsync(submission.Id);
            if (isAdmin)
            {
                return ticket;
            }
            if (ticket == null)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaNotAssignee);
            }
            ticket.EnsureReviewableBy(userId, submission.StatusQa);
            return ticket;
        }

        public async Task<bool> TryPassFullTicketAsync(QaTicket ticket, string? passedBy, DateTime passedDate)
        {
            if (!ticket.IsActiveFull() || await _qaTicketRepository.CountNotPassedAsync(ticket.Id) > 0)
            {
                return false;
            }
            if (await _qaTicketRepository.TryConcludeAsync(ticket.Id, QaAssignmentConst.TICKET_STATUS_PASSED) == 0)
            {
                return false;
            }
            ticket.Pass(passedBy, passedDate);
            return true;
        }

        public async Task<int> CancelTicketAsync(QaTicket ticket, string? cancelledBy, DateTime cancelledDate)
        {
            ticket.Cancel(cancelledBy, cancelledDate);
            if (await _qaTicketRepository.TryCancelAsync(ticket.Id) == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketStatusInvalid);
            }
            return await _qaTicketRepository.ReleaseNotPassedAsync(ticket.Id);
        }

        public async Task EnsureDeletableAsync(List<Submission> submissions)
        {
            var inQaIds = await _qaTicketRepository.GetIdsInOpenTicketAsync(submissions.Select(submission => submission.Id).ToList());
            var inProgressIds = submissions
                .Where(submission => submission.StatusCheck == SubmissionConst.RETURNED)
                .Select(submission => submission.Id)
                .Union(inQaIds)
                .Order()
                .ToList();
            if (inProgressIds.Count > 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorSubmissionInProgressNotDeletable,
                    $"Không được xoá văn bản đang sửa hoặc đang QA: Id = {string.Join(", ", inProgressIds)}");
            }
        }

        public async Task<List<QaCandidate>> SelectAssignableAsync(int projectId, int documentTypeId, string qaUserId,
            List<QaTicketNode>? nodes, int? count)
        {
            var isByNodes = nodes is { Count: > 0 };
            if (isByNodes == count.HasValue)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Chọn đúng một cách giao: theo hộp / hồ sơ hoặc theo số lượng");
            }
            if (count is < 1 or > QaAssignmentConst.TICKET_MAX_DOCUMENTS)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Số lượng phải từ 1 đến {QaAssignmentConst.TICKET_MAX_DOCUMENTS}");
            }
            if (isByNodes && nodes!.Any(node => string.IsNullOrWhiteSpace(node.Box)))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Hồ sơ phải đi kèm hộp");
            }

            var candidates = await _qaTicketRepository.GetCandidatesAsync(projectId, documentTypeId);
            var selected = isByNodes
                ? candidates.Where(candidate => nodes!.Any(node => node.Contains(candidate))).ToList()
                : candidates.Take(count!.Value).ToList();
            if (selected.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaNoSubmissionToAssign);
            }
            if (selected.Count > QaAssignmentConst.TICKET_MAX_DOCUMENTS)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketTooLarge);
            }
            if (await _qaTicketRepository.AnyEnteredByAsync(selected.Select(candidate => candidate.SubmissionId).ToList(), qaUserId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSameAsEntry);
            }
            return selected;
        }
    }

    public record QaAccess(bool IsAdmin, HashSet<(int ProjectId, int DocumentTypeId)> ManagedPairs);

    public record QaCandidate(int SubmissionId, string Box, string ProfileRange);

    public record QaMember(string? ManagedByUserId);

    public record QaTicketNode(string Box, string? ProfileRange)
    {
        public bool Contains(QaCandidate candidate)
        {
            return candidate.Box == Box && (ProfileRange == null || candidate.ProfileRange == ProfileRange);
        }
    }
}
