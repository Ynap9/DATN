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

namespace sh.be.domain.Module.Construction.QaAssignments.Services
{
    public class QaAssignmentDomainService
    {
        private readonly IQaSamplingConfigRepository _qaSamplingConfigRepository;
        private readonly IQaTicketRepository _qaTicketRepository;
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;

        public QaAssignmentDomainService(IQaSamplingConfigRepository qaSamplingConfigRepository,
            IQaTicketRepository qaTicketRepository, IUserRepository userRepository, IRoleRepository roleRepository)
        {
            _qaSamplingConfigRepository = qaSamplingConfigRepository;
            _qaTicketRepository = qaTicketRepository;
            _userRepository = userRepository;
            _roleRepository = roleRepository;
        }

        // Tắt chấm mẫu chỉ khi không còn phiếu chấm mẫu chưa xong (đã tạo / đang chấm / đang bị trả)
        public static void EnsureCanDisable(bool hasOpenSampleTicket)
        {
            if (hasOpenSampleTicket)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSamplingInUse);
            }
        }

        // Mỗi dự án chỉ một kiểu chấm: bật chấm mẫu khi đã có văn bản vào QA chấm toàn bộ (phiếu, lượt chấm, phụ trách theo nút) thì chặn
        public static void EnsureCanEnable(bool hasQaActivity)
        {
            if (hasQaActivity)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSamplingHasQaActivity);
            }
        }

        public async Task<QaSamplingConfig> GetConfigOrDefaultAsync(int projectId)
        {
            return await _qaSamplingConfigRepository.FindByProjectAsync(projectId) ?? QaSamplingConfig.Default(projectId);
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
            // Dự án Lưu trữ chỉ Admin thấy: phiếu của dự án đó coi như không tồn tại với người khác
            if (!CanSeeTicket(access, ticket, userId)
                || (!access.IsAdmin && await _qaTicketRepository.IsProjectArchivedAsync(ticket.ProjectId)))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketNotFound);
            }
            return ticket;
        }

        public async Task<QaTicket?> EnsureReviewableAsync(Submission submission, string userId, bool isAdmin, bool isQaSamplingProject = false)
        {
            var ticket = await _qaTicketRepository.FindBySubmissionAsync(submission.Id);
            if (isQaSamplingProject)
            {
                return await EnsureSampleReviewableAsync(ticket, submission, userId, isAdmin);
            }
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

        // Dự án chấm mẫu: chỉ chấm văn bản của phiếu chấm mẫu; phiếu đang chấm chỉ chấm mẫu (Admin chấm hộ được, tính như QA của phiếu),
        // phiếu đã đạt chỉ chấm lại văn bản chưa QA (mẫu sai đã sửa), phiếu đang bị trả thì chờ người nhập rà lại
        private async Task<QaTicket> EnsureSampleReviewableAsync(QaTicket? ticket, Submission submission, string userId, bool isAdmin)
        {
            if (ticket == null || !ticket.IsSample() || ticket.Status == QaAssignmentConst.TICKET_STATUS_CANCELLED)
            {
                throw new UserFriendlyException(isAdmin ? ErrorCodes.ConstructionErrorQaSubmissionNotSample : ErrorCodes.ConstructionErrorQaNotAssignee);
            }
            if (!isAdmin && !ticket.IsAssignedTo(userId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaNotAssignee);
            }
            switch (ticket.Status)
            {
                case QaAssignmentConst.TICKET_STATUS_ACTIVE:
                    var holder = await _qaTicketRepository.FindQaHolderAsync(submission.Id);
                    if (holder is not { IsSample: true })
                    {
                        throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSubmissionNotSample);
                    }
                    break;
                case QaAssignmentConst.TICKET_STATUS_PASSED:
                    if (submission.StatusQa != SubmissionConst.QA_NOT_REVIEWED)
                    {
                        throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSubmissionLocked);
                    }
                    break;
                default:
                    throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSubmissionLocked);
            }
            return ticket;
        }

        // Bốc mẫu một vòng trên các văn bản còn thuộc phiếu nhập liệu: văn bản đang có người giữ QA ở phiếu khác bị bỏ khỏi phiếu, thêm dòng QA cho văn bản
        // chưa có, bỏ dòng của văn bản đã rời phiếu, n / k theo cấu hình hiện tại của dự án, seed mới; phiếu sang đang chấm
        public async Task<SampleRoundResult> StartSampleRoundAsync(QaTicket ticket, List<int> submissionIds, string? startedBy, DateTime now)
        {
            var config = await GetConfigOrDefaultAsync(ticket.ProjectId);
            var skippedIds = await _qaTicketRepository.GetHeldByOtherTicketAsync(submissionIds, ticket.Id);
            var ids = submissionIds.Except(skippedIds).Distinct().Order().ToList();
            if (ids.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSampleNotReady);
            }
            var sampleSize = QaSamplingDomainService.CalculateSampleSize(ids.Count, config.SamplePercent);
            var failThreshold = QaSamplingDomainService.CalculateFailThreshold(sampleSize, config.ThresholdPercent);
            var seed = Random.Shared.Next();
            var sampleIds = QaSamplingDomainService.SelectSimpleRandom(ids, sampleSize, seed).ToHashSet();

            var idSet = ids.ToHashSet();
            var holders = await _qaTicketRepository.GetQaHoldersAsync(ticket.Id);
            _qaTicketRepository.DeleteQaHolders(holders.Where(holder => !idSet.Contains(holder.SubmissionId)));
            foreach (var holder in holders.Where(holder => idSet.Contains(holder.SubmissionId)))
            {
                holder.MarkSample(sampleIds.Contains(holder.SubmissionId), startedBy, now);
            }
            var heldIds = holders.Select(holder => holder.SubmissionId).ToHashSet();
            var newHolders = ids.Where(id => !heldIds.Contains(id))
                .Select(id =>
                {
                    var holder = SubmissionUser.Create(id, ticket.ProjectId, ticket.DocumentTypeId, RoleConstants.ROLE_QA, ticket.QaUserId, ticket.Id, startedBy, now);
                    holder.MarkSample(sampleIds.Contains(id), startedBy, now);
                    return holder;
                })
                .ToList();
            if (newHolders.Count > 0)
            {
                await _qaTicketRepository.AddQaAssignmentsAsync(newHolders);
            }
            ticket.StartRound(ids.Count, sampleSize, failThreshold - 1, config.SamplePercent, config.ThresholdPercent, QaAssignmentConst.DEFAULT_STRATEGY,
                seed, true, startedBy, now);
            return new SampleRoundResult(ids.Count, sampleSize, failThreshold, skippedIds);
        }

        // Cập nhật số mẫu đã chấm / số sai theo lượt chấm đầu của mỗi mẫu trong vòng rồi chốt nếu đủ: trả PASSED / REJECTED, null khi chưa chốt
        public async Task<string?> EvaluateSampleTicketAsync(QaTicket ticket, string? modifiedBy, DateTime now)
        {
            var (reviewedCount, failedCount) = await _qaTicketRepository.CountFirstSampleReviewsAsync(ticket.Id, ticket.RoundStartedDate);
            ticket.RecordFirstReviews(reviewedCount, failedCount, modifiedBy, now);
            var result = ticket.Evaluate();
            if (result == null || await _qaTicketRepository.TryConcludeAsync(ticket.Id, result) == 0)
            {
                return null;
            }
            if (result == QaAssignmentConst.TICKET_STATUS_PASSED)
            {
                ticket.Pass(modifiedBy, now);
            }
            else
            {
                ticket.Reject(modifiedBy, now);
            }
            return result;
        }

        // Mẫu bị chấm Không đạt ít nhất một lần trong vòng hiện tại
        public Task<List<int>> GetFailedSampleIdsAsync(QaTicket ticket)
        {
            return _qaTicketRepository.GetFailedSampleIdsAsync(ticket.Id, ticket.RoundStartedDate);
        }

        // Văn bản ngoài mẫu của phiếu
        public async Task<List<int>> GetNotSampleIdsAsync(QaTicket ticket)
        {
            return (await _qaTicketRepository.GetQaHoldersAsync(ticket.Id))
                .Where(holder => !holder.IsSample)
                .Select(holder => holder.SubmissionId)
                .ToList();
        }

        // Bỏ dòng QA của văn bản đã rời phiếu nhập liệu (về pool / bị thu hồi), giảm số văn bản của phiếu; trả số dòng đã bỏ
        public async Task<int> RemoveHoldersOutsideAsync(QaTicket ticket, IReadOnlySet<int> keptSubmissionIds, string? modifiedBy, DateTime now)
        {
            var removedHolders = (await _qaTicketRepository.GetQaHoldersAsync(ticket.Id))
                .Where(holder => !keptSubmissionIds.Contains(holder.SubmissionId))
                .ToList();
            if (removedHolders.Count == 0)
            {
                return 0;
            }
            _qaTicketRepository.DeleteQaHolders(removedHolders);
            ticket.DecreaseDocuments(removedHolders.Count, modifiedBy, now);
            return removedHolders.Count;
        }

        // Đọc lại phiếu sau khi đã khoá cặp (lượt khác có thể vừa đổi trạng thái)
        public Task ReloadTicketAsync(QaTicket ticket)
        {
            return _qaTicketRepository.ReloadAsync(ticket);
        }

        // Người nhập không sửa văn bản đã kiểm của phiếu đang chấm mẫu (mẫu không lệch); trả phiếu chấm mẫu của văn bản (null khi không có)
        public async Task<QaTicket?> EnsureCheckableBySampleAsync(Submission submission)
        {
            var ticket = await _qaTicketRepository.FindBySubmissionAsync(submission.Id);
            if (ticket == null || !ticket.IsSample())
            {
                return null;
            }
            if (ticket.Status == QaAssignmentConst.TICKET_STATUS_ACTIVE && submission.StatusCheck == SubmissionConst.CHECKED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSubmissionLocked);
            }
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

    public record SampleRoundResult(int DocumentCount, int SampleSize, int FailThreshold, List<int> SkippedSubmissionIds);

    public record QaAccess(bool IsAdmin, HashSet<(int ProjectId, int DocumentTypeId)> ManagedPairs);

    public record QaCandidate(int SubmissionId, string Box, string ProfileRange);

    public record QaTicketNode(string Box, string? ProfileRange)
    {
        public bool Contains(QaCandidate candidate)
        {
            return candidate.Box == Box && (ProfileRange == null || candidate.ProfileRange == ProfileRange);
        }
    }
}
