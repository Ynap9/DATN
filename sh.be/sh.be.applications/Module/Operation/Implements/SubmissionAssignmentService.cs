using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Construction.Dtos.QaAssignment;
using sh.be.applications.Module.Construction.Interfaces.Services;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.domain.Base;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Repositories;
using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.applications.Module.Operation.Implements
{
    // Luật phân việc chen vào luồng xem / kiểm / QA hồ sơ
    public class SubmissionAssignmentService : BaseService, ISubmissionAssignmentService
    {
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly IProjectMemberRepository _projectMemberRepository;
        private readonly IAssignmentQuery _assignmentQuery;
        private readonly AssignmentDomainService _assignmentDomainService;

        public SubmissionAssignmentService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<SubmissionAssignmentService> logger,
            IRequestContext requestContext, TimeProvider timeProvider,
            IAssignmentRepository assignmentRepository, IProjectMemberRepository projectMemberRepository, IAssignmentQuery assignmentQuery,
            AssignmentDomainService assignmentDomainService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _assignmentRepository = assignmentRepository;
            _projectMemberRepository = projectMemberRepository;
            _assignmentQuery = assignmentQuery;
            _assignmentDomainService = assignmentDomainService;
        }

        // Dự án còn phụ trách QA theo hộp / hồ sơ đang hoạt động hay không (chặn bật chấm mẫu giữa chừng)
        public Task<bool> HasActiveQaOwnershipAsync(int projectId)
        {
            _logger.LogInformation($"{nameof(HasActiveQaOwnershipAsync)}, projectId={projectId}");
            return _assignmentRepository.HasActiveQaOwnershipAsync(projectId);
        }

        // QA được phân chấm người nhập đó ở cặp (dự án chấm mẫu); null = chưa phân
        public Task<string?> FindSampleReviewerAsync(int projectId, int documentTypeId, string dataUserId)
        {
            _logger.LogInformation($"{nameof(FindSampleReviewerAsync)}, projectId={projectId}, documentTypeId={documentTypeId}, dataUserId={dataUserId}");
            return _assignmentRepository.FindSampleReviewerAsync(projectId, documentTypeId, dataUserId);
        }

        // Trả người giữ mà danh sách phải lọc theo; null = không giới hạn
        public Task<string?> ResolveRestrictedUserIdAsync(int projectId, int documentTypeId, string userId)
        {
            _logger.LogInformation($"{nameof(ResolveRestrictedUserIdAsync)}, projectId={projectId}, documentTypeId={documentTypeId}, userId={userId}");
            return _assignmentDomainService.ResolveRestrictedUserIdAsync(projectId, documentTypeId, userId);
        }

        // Chặn xem chi tiết / lịch sử văn bản không thuộc phạm vi người gọi
        public Task EnsureCanViewAsync(Submission submission, string userId)
        {
            _logger.LogInformation($"{nameof(EnsureCanViewAsync)}, submissionId={submission.Id}, userId={userId}");
            return _assignmentDomainService.EnsureCanViewAsync(submission, userId);
        }

        // Chặn kiểm tra văn bản người gọi không giữ hoặc đã QA đạt
        public Task EnsureCanCheckAsync(Submission submission, string userId)
        {
            _logger.LogInformation($"{nameof(EnsureCanCheckAsync)}, submissionId={submission.Id}, userId={userId}");
            return _assignmentDomainService.EnsureCanCheckAsync(submission, userId);
        }

        // Khoá cặp trước khoá dòng văn bản để Check / chấm QA cùng chiều khoá với Xoá / import / giao việc, tránh deadlock
        public Task LockPairBeforeSubmissionAsync(Project project, int documentTypeId)
        {
            _logger.LogInformation($"{nameof(LockPairBeforeSubmissionAsync)}, projectId={project.Id}, documentTypeId={documentTypeId}");
            return _assignmentDomainService.LockPairBeforeSubmissionAsync(project, documentTypeId);
        }

        // Đưa văn bản vừa kiểm xong vào đợt QA của QA phụ trách nút, chưa có đợt mở thì tạo đợt mới; dự án không QA thì chỉ xét chốt phiếu nhập liệu;
        // dự án chấm mẫu thì phiếu nhập liệu kiểm xong hết tạo phiếu chờ bốc mẫu cho QA được phân chấm người nhập
        public async Task<List<SampleReadyDto>> AssignCheckedToQaAsync(Submission submission, string userId, DateTime now)
        {
            _logger.LogInformation($"{nameof(AssignCheckedToQaAsync)}, submissionId={submission.Id}, userId={userId}");
            var project = await _projectMemberRepository.FindProjectAsync(submission.ProjectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            // Kiểm lại người giữ sau khi Check đã ghi hồ sơ trong transaction: văn bản vừa bị thu hồi / chuyển / gỡ thành viên giữa chừng thì 820, Check rollback
            await _assignmentDomainService.EnsureCanCheckAsync(submission, userId);
            // Dự án không QA: kiểm xong là xong — không giao QA, phiếu nhập liệu của người giữ DONE khi mọi văn bản của phiếu đã kiểm
            if (!project.IsQaEnabled)
            {
                var dataHolder = await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_DATA);
                if (dataHolder != null)
                {
                    var dataTicket = await _assignmentRepository.FindTicketByIdAsync(dataHolder.TicketId)
                        ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
                    await _assignmentDomainService.TryMarkDoneAsync(dataTicket, project.IsQaEnabled, now);
                }
                return [];
            }

            if (await _assignmentRepository.IsQaSamplingEnabledAsync(project.Id))
            {
                var dataHolder = await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_DATA);
                if (dataHolder == null)
                {
                    return [];
                }
                var dataTicket = await _assignmentRepository.FindTicketByIdAsync(dataHolder.TicketId)
                    ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
                return await CreateSampleWaitingAsync([dataTicket], userId, now);
            }

            var owner = await _assignmentDomainService.ResolveQaOwnerForCheckedAsync(submission);
            if (owner == null)
            {
                return [];
            }

            var qaBatch = await _assignmentRepository.FindOpenQaBatchAsync(submission.ProjectId, submission.DocumentTypeId, owner.QaUserId, 1);
            if (qaBatch == null)
            {
                qaBatch = QaTicket.CreateFull(submission.ProjectId, submission.DocumentTypeId, owner.QaUserId, 1, userId, now);
                _assignmentRepository.AddQaTicket(qaBatch);
                await _unitOfWork.SaveChangesAsync();
            }
            else
            {
                qaBatch.AddDocuments(1, userId, now);
            }
            await _assignmentRepository.AddHoldersAsync([SubmissionUser.Create(submission.Id, submission.ProjectId, submission.DocumentTypeId,
                RoleConstants.ROLE_QA, owner.QaUserId, qaBatch.Id, userId, now)]);
            var ownershipTicket = await _assignmentRepository.FindTicketByIdAsync(owner.TicketId)
                ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
            ownershipTicket.AddDocuments(1, userId, now);
            return [];
        }

        // Người giữ và văn bản còn thuộc phiếu nhập liệu
        public async Task<SampleTicketSourceDto?> FindSampleSourceAsync(int dataTicketId)
        {
            _logger.LogInformation($"{nameof(FindSampleSourceAsync)}, dataTicketId={dataTicketId}");
            var dataTicket = await _assignmentRepository.FindTicketByIdAsync(dataTicketId);
            if (dataTicket == null)
            {
                return null;
            }
            return new SampleTicketSourceDto
            {
                DataTicketId = dataTicket.Id,
                EntryUserId = dataTicket.AssigneeUserId,
                Documents = (await _assignmentRepository.GetDataTicketDocumentsAsync(dataTicketId))
                    .Select(row => new SampleSourceDocumentDto { SubmissionId = row.SubmissionId, StatusCheck = row.StatusCheck, StatusQa = row.StatusQa })
                    .ToList(),
            };
        }

        // Phiếu chấm mẫu trượt: mỗi văn bản của phiếu +1 lần trả trừ mẫu sai (đã +1 lúc bị chấm Không đạt); quá lần cho phép thì về pool như luật trả lẻ
        public async Task<List<int>> ReturnSampleTicketAsync(int dataTicketId, IReadOnlyCollection<int> skipIncreaseSubmissionIds, string userId, DateTime now)
        {
            _logger.LogInformation($"{nameof(ReturnSampleTicketAsync)}, dataTicketId={dataTicketId}, skipIncreaseCount={skipIncreaseSubmissionIds.Count}, userId={userId}");
            var dataTicket = await _assignmentRepository.FindTicketByIdAsync(dataTicketId)
                ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
            List<int> releasedSubmissionIds = [];
            foreach (var holder in await _assignmentRepository.GetDataHoldersOfTicketAsync(dataTicketId))
            {
                if (skipIncreaseSubmissionIds.Contains(holder.SubmissionId) || !holder.IncreaseReturnAndShouldRelease(userId, now))
                {
                    continue;
                }
                _assignmentRepository.DeleteHolder(holder);
                releasedSubmissionIds.Add(holder.SubmissionId);
            }
            if (releasedSubmissionIds.Count > 0)
            {
                if (dataTicket.Status == AssignmentConst.STATUS_ACTIVE)
                {
                    dataTicket.DecreaseDocuments(releasedSubmissionIds.Count, userId, now);
                }
                var holderFullName = (await _assignmentQuery.FindFullNames([dataTicket.AssigneeUserId])).GetValueOrDefault(dataTicket.AssigneeUserId) ?? dataTicket.AssigneeUserId;
                AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_RELEASE_TO_POOL, AuditLogConstants.ACTION_TYPE_DELETE,
                    $"{releasedSubmissionIds.Count} văn bản bị trả quá {AssignmentConst.ENTRY_RETURNS_BEFORE_POOL} lần khi phiếu chấm mẫu trượt, về pool (người nhập {holderFullName}, phiếu #{dataTicket.Id})",
                    new { SubmissionIds = releasedSubmissionIds, HolderUserId = dataTicket.AssigneeUserId, TicketId = dataTicket.Id }, null);
            }
            await _unitOfWork.SaveChangesAsync();
            return releasedSubmissionIds;
        }

        // Phiếu nhập liệu DONE khi mọi văn bản đã QA đạt
        public async Task TryMarkDataTicketDoneAsync(int dataTicketId, DateTime now)
        {
            _logger.LogInformation($"{nameof(TryMarkDataTicketDoneAsync)}, dataTicketId={dataTicketId}");
            var dataTicket = await _assignmentRepository.FindTicketByIdAsync(dataTicketId)
                ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
            await _assignmentDomainService.TryMarkDoneAsync(dataTicket, true, now);
        }

        // Tạo phiếu chờ bốc mẫu cho các phiếu nhập liệu đủ điều kiện, lưu để có Id, ghi audit; trả để báo QA sau commit
        private async Task<List<SampleReadyDto>> CreateSampleWaitingAsync(List<AssignmentTicket> dataTickets, string userId, DateTime now)
        {
            List<QaTicket> createdTickets = [];
            foreach (var dataTicket in dataTickets)
            {
                var createdTicket = await _assignmentDomainService.TryCreateSampleWaitingAsync(dataTicket, userId, now);
                if (createdTicket != null)
                {
                    createdTickets.Add(createdTicket);
                }
            }
            if (createdTickets.Count == 0)
            {
                return [];
            }
            await _unitOfWork.SaveChangesAsync();
            var entryUserNames = await _assignmentQuery.FindFullNames(dataTickets.Select(ticket => ticket.AssigneeUserId).Distinct().ToList());
            List<SampleReadyDto> readyTickets = [];
            foreach (var createdTicket in createdTickets)
            {
                var dataTicket = dataTickets.First(ticket => ticket.Id == createdTicket.DataTicketId);
                AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_WAITING, AuditLogConstants.ACTION_TYPE_CREATE,
                    $"Phiếu nhập liệu #{dataTicket.Id} kiểm xong {createdTicket.DocumentCount} văn bản, tạo phiếu QA #{createdTicket.Id} chờ bốc mẫu",
                    null, new { createdTicket.Id, createdTicket.DataTicketId, createdTicket.QaUserId, createdTicket.DocumentCount });
                readyTickets.Add(ToSampleReady(createdTicket, dataTicket.AssigneeUserId, entryUserNames.GetValueOrDefault(dataTicket.AssigneeUserId)));
            }
            return readyTickets;
        }

        public static SampleReadyDto ToSampleReady(QaTicket ticket, string entryUserId, string? entryUserName)
        {
            return new SampleReadyDto
            {
                QaTicketId = ticket.Id,
                ProjectId = ticket.ProjectId,
                DocumentTypeId = ticket.DocumentTypeId,
                QaUserId = ticket.QaUserId,
                EntryUserId = entryUserId,
                EntryUserName = entryUserName,
                DocumentCount = ticket.DocumentCount,
                IsNextRound = ticket.Round > 1,
            };
        }

        // Đưa văn bản đã QA vừa bị import đổi ô vào đợt QA như Check nhưng theo lô: mỗi QA phụ trách một lần AddDocuments, một lần AddHoldersAsync; văn bản đang có người giữ QA hoặc không có QA phụ trách giữ nguyên Chờ QA
        public async Task AssignReimportedToQaAsync(List<Submission> submissions, string userId, DateTime now)
        {
            _logger.LogInformation($"{nameof(AssignReimportedToQaAsync)}, submissionCount={submissions.Count}, userId={userId}");
            if (submissions.Count == 0)
            {
                return;
            }
            await AssignToQaOwnersAsync(submissions, userId, now);
        }

        // Gắn văn bản đang chờ QA cho QA vừa bật lại, mỗi lô tối đa một đợt QA; lưu giữa các lô để đợt đã đầy không nhận thêm
        public async Task<int> AssignWaitingToReactivatedQaAsync(int projectId, int documentTypeId, string qaUserId, string userId, DateTime now)
        {
            _logger.LogInformation($"{nameof(AssignWaitingToReactivatedQaAsync)}, projectId={projectId}, documentTypeId={documentTypeId}, qaUserId={qaUserId}, userId={userId}");
            var submissions = await _assignmentRepository.GetWaitingQaSubmissionsInOwnedNodesAsync(projectId, documentTypeId, qaUserId);
            var assignedCount = 0;
            foreach (var submissionChunk in submissions.Chunk(QaAssignmentConst.TICKET_MAX_DOCUMENTS))
            {
                assignedCount += await AssignToQaOwnersAsync([.. submissionChunk], userId, now);
                await _unitOfWork.SaveChangesAsync();
            }
            return assignedCount;
        }

        // Văn bản cùng cặp vào đợt QA của QA phụ trách theo luật ResolveQaOwnersForCheckedAsync, cộng phiếu phụ trách; trả số văn bản đã gắn
        private async Task<int> AssignToQaOwnersAsync(List<Submission> submissions, string userId, DateTime now)
        {
            var assignedCount = 0;
            var ownerBySubmissionId = await _assignmentDomainService.ResolveQaOwnersForCheckedAsync(submissions);
            foreach (var ownerGroup in submissions.Where(submission => ownerBySubmissionId.ContainsKey(submission.Id)).GroupBy(submission => ownerBySubmissionId[submission.Id]))
            {
                var owner = ownerGroup.Key;
                var documentCount = ownerGroup.Count();
                var qaBatch = await _assignmentRepository.FindOpenQaBatchAsync(submissions[0].ProjectId, submissions[0].DocumentTypeId, owner.QaUserId, documentCount);
                if (qaBatch == null)
                {
                    qaBatch = QaTicket.CreateFull(submissions[0].ProjectId, submissions[0].DocumentTypeId, owner.QaUserId, documentCount, userId, now);
                    _assignmentRepository.AddQaTicket(qaBatch);
                    await _unitOfWork.SaveChangesAsync();
                }
                else
                {
                    qaBatch.AddDocuments(documentCount, userId, now);
                }
                await _assignmentRepository.AddHoldersAsync(ownerGroup
                    .Select(submission => SubmissionUser.Create(submission.Id, submission.ProjectId, submission.DocumentTypeId, RoleConstants.ROLE_QA, owner.QaUserId,
                        qaBatch.Id, userId, now))
                    .ToList());
                var ownershipTicket = await _assignmentRepository.FindTicketByIdAsync(owner.TicketId)
                    ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
                ownershipTicket.AddDocuments(documentCount, userId, now);
                assignedCount += documentCount;
            }
            return assignedCount;
        }

        // Cập nhật người giữ / phiếu nhập liệu theo kết quả QA: về pool khi cần, chốt phiếu DONE khi mọi văn bản đã đạt; trả người nhập đang giữ lúc chấm
        public async Task<string?> ApplyQaResultToAssignmentAsync(Submission submission, int newStatusQa, string userId, DateTime now)
        {
            _logger.LogInformation($"{nameof(ApplyQaResultToAssignmentAsync)}, submissionId={submission.Id}, newStatusQa={newStatusQa}, userId={userId}");
            var result = await _assignmentDomainService.ApplyQaResultAsync(submission, newStatusQa, userId, now);
            if (result == null)
            {
                return null;
            }

            if (result.ReleaseReason != null)
            {
                var holderFullName = (await _assignmentQuery.FindFullNames([result.HolderUserId])).GetValueOrDefault(result.HolderUserId) ?? result.HolderUserId;
                AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_RELEASE_TO_POOL, AuditLogConstants.ACTION_TYPE_DELETE,
                    $"Văn bản {submission.FileName} {result.ReleaseReason}, về pool (người nhập {holderFullName}, phiếu #{result.Ticket.Id})",
                    new { SubmissionId = submission.Id, result.HolderUserId, TicketId = result.Ticket.Id }, null);
                await _unitOfWork.SaveChangesAsync();
                // Văn bản cuối của phiếu nhập liệu về pool thì phiếu chấm mẫu của phiếu đó không còn gì để chấm
                await AuditCancelledEmptySampleTicketsAsync([result.Ticket.Id], userId, now);
            }
            await _assignmentDomainService.TryMarkDoneAsync(result.Ticket, true, now);
            return result.HolderUserId;
        }

        // Gỡ người giữ của văn bản bị xoá: xoá dòng giữ Data / QA, trừ phiếu nhập liệu còn ACTIVE rồi xét chốt DONE
        public async Task<List<SampleReadyDto>> ReleaseDeletedSubmissionsAsync(List<Submission> submissions, string userId, DateTime now)
        {
            var submissionIds = submissions.Select(s => s.Id).ToList();
            _logger.LogInformation($"{nameof(ReleaseDeletedSubmissionsAsync)}, submissionIds={string.Join(",", submissionIds)}, userId={userId}");
            if (submissions.Count == 0)
            {
                return [];
            }
            var project = await _projectMemberRepository.FindProjectAsync(submissions[0].ProjectId)
                ?? throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            var holders = await _assignmentRepository.GetHoldersAsync(submissionIds);
            if (holders.Count == 0)
            {
                return [];
            }

            List<AssignmentTicket> activeDataTickets = [];
            foreach (var ticketHolders in holders.Where(h => h.Role == RoleConstants.ROLE_DATA).GroupBy(h => h.TicketId))
            {
                var ticket = await _assignmentRepository.FindTicketByIdAsync(ticketHolders.Key)
                    ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
                if (ticket.Status == AssignmentConst.STATUS_ACTIVE)
                {
                    ticket.DecreaseDocuments(ticketHolders.Count(), userId, now);
                    activeDataTickets.Add(ticket);
                }
            }
            foreach (var holder in holders)
            {
                _assignmentRepository.DeleteHolder(holder);
            }
            await _unitOfWork.SaveChangesAsync();

            foreach (var ticket in activeDataTickets)
            {
                await _assignmentDomainService.TryMarkDoneAsync(ticket, project.IsQaEnabled, now);
            }
            if (!project.IsQaEnabled || !await _assignmentRepository.IsQaSamplingEnabledAsync(project.Id))
            {
                return [];
            }

            // Dự án chấm mẫu: phiếu nhập liệu không còn văn bản thì huỷ phiếu chấm mẫu; phần còn lại đã kiểm xong hết thì tạo phiếu chờ bốc mẫu
            var dataTicketIds = holders.Where(h => h.Role == RoleConstants.ROLE_DATA).Select(h => h.TicketId).Distinct().ToList();
            await AuditCancelledEmptySampleTicketsAsync(dataTicketIds, userId, now);
            return await CreateSampleWaitingAsync(activeDataTickets, userId, now);
        }

        // Huỷ phiếu chấm mẫu chưa xong của phiếu nhập liệu đã rỗng, ghi audit lý do
        public async Task AuditCancelledEmptySampleTicketsAsync(IReadOnlyCollection<int> dataTicketIds, string userId, DateTime now)
        {
            foreach (var cancelledTicket in await _assignmentDomainService.CancelEmptySampleTicketsAsync(dataTicketIds, userId, now))
            {
                AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_CANCEL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Huỷ phiếu QA #{cancelledTicket.Id}: {QaAssignmentConst.CANCEL_REASON_EMPTY}",
                    new { cancelledTicket.Id, cancelledTicket.DataTicketId }, new { cancelledTicket.Id, cancelledTicket.Status });
            }
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
