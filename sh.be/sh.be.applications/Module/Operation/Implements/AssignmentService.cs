using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Module.Construction.Dtos.QaAssignment;
using sh.be.applications.Module.Construction.Implements;
using sh.be.applications.Module.Core.Dtos.Notification;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.applications.Module.Operation.Dtos.Assignment;
using sh.be.applications.Module.Operation.Interfaces.Queries;
using sh.be.applications.Module.Operation.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Repositories;
using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Core;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.BaseRequest;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Text.Json;

namespace sh.be.applications.Module.Operation.Implements
{
    public class AssignmentService : BaseService, IAssignmentService
    {
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly IAssignmentQuery _assignmentQuery;
        private readonly AssignmentDomainService _assignmentDomainService;
        private readonly ProjectMemberDomainService _projectMemberDomainService;
        private readonly INotificationService _notificationService;

        public AssignmentService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<AssignmentService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IAssignmentRepository assignmentRepository, IAssignmentQuery assignmentQuery, AssignmentDomainService assignmentDomainService,
            ProjectMemberDomainService projectMemberDomainService, INotificationService notificationService
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _assignmentRepository = assignmentRepository;
            _assignmentQuery = assignmentQuery;
            _assignmentDomainService = assignmentDomainService;
            _projectMemberDomainService = projectMemberDomainService;
            _notificationService = notificationService;
        }

        // Người nhập của cặp kèm QA được phân (dự án chấm mẫu); phạm vi Leader của cặp như các API chia phiếu
        public async Task<BaseResponsePagingDto<GetListQaReviewerDto>> FindQaReviewerPaging(int projectId, int documentTypeId, FindPagingQaReviewerDto dto)
        {
            _logger.LogInformation($"{nameof(FindQaReviewerPaging)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > AssignmentConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {AssignmentConst.MAX_PAGE_SIZE}");
            }
            await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), false);
            return await _assignmentQuery.FindQaReviewerPaging(projectId, documentTypeId, dto);
        }

        // Phân (hoặc bỏ phân khi qaUserId = null) QA chấm các người nhập của cặp; chỉ dự án chấm mẫu
        public async Task<UpdateQaReviewerResultDto> UpdateQaReviewer(int projectId, int documentTypeId, UpdateQaReviewerDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateQaReviewer)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, currentUserId, true);
            QaReviewerChange change;
            List<SampleReadyDto> readyTickets;
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                var now = GetVietnamTime();
                change = await _assignmentDomainService.ApplyQaReviewerAsync(access, dto.DataUserIds, dto.QaUserId, currentUserId, now);
                if (change.AssignedDataUserIds.Count > 0 && dto.QaUserId != null)
                {
                    var qaFullName = (await _assignmentQuery.FindFullNames([dto.QaUserId])).GetValueOrDefault(dto.QaUserId) ?? dto.QaUserId;
                    AddAuditLog(AuditLogConstants.ACTION_QA_REVIEWER_ASSIGN, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Phân QA {qaFullName} chấm {change.AssignedDataUserIds.Count} người nhập ở dự án {access.Project.Name} · {access.DocumentType.Name}",
                        null, new { projectId, documentTypeId, dto.QaUserId, DataUserIds = change.AssignedDataUserIds });
                }
                if (change.UnassignedDataUserIds.Count > 0)
                {
                    AddAuditLog(AuditLogConstants.ACTION_QA_REVIEWER_UNASSIGN, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Bỏ phân QA của {change.UnassignedDataUserIds.Count} người nhập ở dự án {access.Project.Name} · {access.DocumentType.Name}",
                        new { projectId, documentTypeId, DataUserIds = change.UnassignedDataUserIds }, null);
                }
                await _unitOfWork.SaveChangesAsync();
                readyTickets = await AuditSampleTicketChangesAsync(change.ReadyTickets, change.CancelledTickets, "bỏ phân QA của người nhập");
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(UpdateQaReviewer)}, projectId={projectId}, documentTypeId={documentTypeId}");
                await transaction.RollbackAsync();
                throw;
            }

            // Chỉ báo QA khi có người nhập mới được phân hoặc đổi sang QA này; phân lại đúng QA cũ thì không báo
            if (dto.QaUserId != null && change.AssignedDataUserIds.Count > 0)
            {
                await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_ASSIGNED, projectId, documentTypeId, dto.QaUserId, RoleConstants.ROLE_QA, []);
            }
            await NotifySampleReadyAsync(readyTickets);
            return new UpdateQaReviewerResultDto
            {
                AssignedCount = change.AssignedDataUserIds.Count,
                UnassignedCount = change.UnassignedDataUserIds.Count,
                UnchangedCount = change.UnchangedCount,
            };
        }

        public async Task<BaseResponsePagingDto<AssignmentNodeDto>> FindTree(int projectId, int documentTypeId, FindAssignmentTreeDto dto)
        {
            _logger.LogInformation($"{nameof(FindTree)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            AssignmentDomainService.EnsureAssignableRole(dto.Role);
            if (dto.PageSize <= 0 || dto.PageSize > AssignmentConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {AssignmentConst.MAX_PAGE_SIZE}");
            }
            await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), false);
            return await _assignmentQuery.FindBoxNodes(projectId, documentTypeId, dto);
        }

        public async Task<BaseResponsePagingDto<AssignmentNodeDto>> FindProfiles(int projectId, int documentTypeId, FindAssignmentProfilesDto dto)
        {
            _logger.LogInformation($"{nameof(FindProfiles)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            AssignmentDomainService.EnsureAssignableRole(dto.Role);
            if (dto.PageSize == 0)
            {
                dto.PageSize = AssignmentConst.PROFILE_PAGE_SIZE_DEFAULT;
            }
            if (dto.PageSize < 0 || dto.PageSize > AssignmentConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {AssignmentConst.MAX_PAGE_SIZE}");
            }
            await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), false);
            return await _assignmentQuery.FindProfileNodes(projectId, documentTypeId, dto);
        }

        public async Task<AssignmentPreviewDto> Preview(int projectId, int documentTypeId, AssignmentRequestDto dto)
        {
            _logger.LogInformation($"{nameof(Preview)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), true);
            var plan = await _assignmentDomainService.PlanAsync(access, dto.Role, dto.AssigneeUserId,
                dto.Items.Select(item => new AssignmentItem(item.Box, item.ProfileRange)).ToList());

            var blockErrors = AssignmentDomainService.ResolveBlockErrors(plan);
            List<string> warnings = [];
            if (plan.ReturnedToSameDocuments > 0)
            {
                warnings.Add($"{plan.ReturnedToSameDocuments} văn bản từng về pool từ chính người nhận");
            }
            if (plan.KeptByHolderDocuments > 0)
            {
                warnings.Add($"{plan.KeptByHolderDocuments} văn bản đã kiểm hoặc đang bị trả vẫn ở người đang giữ");
            }
            if (plan.DoneDocuments > 0)
            {
                warnings.Add(string.Format(AssignmentConst.DONE_DOCUMENTS_WARNING_FORMAT, plan.DoneDocuments));
            }
            var holderNames = await _assignmentQuery.FindFullNames(plan.Conflicts.Select(conflict => conflict.HolderUserId).Distinct().ToList());
            return new AssignmentPreviewDto
            {
                Role = plan.Role,
                TotalDocuments = plan.TotalDocuments,
                NewDocuments = plan.NewSubmissionIds.Count,
                AlreadyHeldDocuments = plan.AlreadyHeldDocuments,
                ConflictDocuments = plan.ConflictDocuments,
                LaterDocuments = plan.LaterDocuments,
                SameAsEntryDocuments = plan.SameAsEntryDocuments,
                ReturnedToSameDocuments = plan.ReturnedToSameDocuments,
                Conflicts = plan.Conflicts
                    .Select(conflict => new AssignmentConflictDto
                    {
                        Box = conflict.Box,
                        ProfileRange = conflict.ProfileRange,
                        HolderUserId = conflict.HolderUserId,
                        HolderFullName = holderNames.GetValueOrDefault(conflict.HolderUserId),
                        DocumentCount = conflict.DocumentCount,
                        IsOwner = conflict.IsOwner,
                    })
                    .ToList(),
                NormalizedItems = plan.Nodes.Select(node => new AssignmentItemDto { Box = node.Box, ProfileRange = node.ProfileRange }).ToList(),
                EmptyItems = plan.EmptyItems.Select(item => new AssignmentItemDto { Box = item.Box, ProfileRange = item.ProfileRange }).ToList(),
                CanSave = blockErrors.Count == 0,
                BlockReasons = blockErrors.Select(error => error.Message).ToList(),
                Warnings = warnings,
            };
        }

        // Giao một người văn bản theo hộp / hồ sơ: Data một phiếu nhập liệu mới, QA thêm phụ trách nút và văn bản đã kiểm vào đợt QA
        public async Task<ViewAssignmentTicketDto> Assign(int projectId, int documentTypeId, AssignmentRequestDto dto)
        {
            _logger.LogInformation($"{nameof(Assign)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, currentUserId, true);
            var items = dto.Items.Select(item => new AssignmentItem(item.Box, item.ProfileRange)).ToList();
            var assigneeFullName = (await _assignmentQuery.FindFullNames([dto.AssigneeUserId])).GetValueOrDefault(dto.AssigneeUserId) ?? dto.AssigneeUserId;
            var now = GetVietnamTime();

            AssignmentTicket ticket;
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _assignmentRepository.LockPairAsync(projectId, documentTypeId);
                var plan = await _assignmentDomainService.PlanAsync(access, dto.Role, dto.AssigneeUserId, items);
                AssignmentDomainService.EnsurePlanSavable(plan);

                if (plan.Role == RoleConstants.ROLE_DATA)
                {
                    ticket = AssignmentTicket.CreateManual(projectId, documentTypeId, plan.AssigneeUserId, RoleConstants.ROLE_DATA,
                        plan.NewSubmissionIds.Count, null, currentUserId, now);
                    _assignmentRepository.AddTicket(ticket);
                    await _unitOfWork.SaveChangesAsync();

                    _assignmentRepository.AddTicketItems(plan.Nodes.Select(node => AssignmentTicketItem.Create(ticket.Id, node.Box, node.ProfileRange)).ToList());
                    await _assignmentRepository.AddHoldersAsync(plan.NewSubmissionIds
                        .Select(submissionId => SubmissionUser.CreateEntry(submissionId, projectId, documentTypeId, plan.AssigneeUserId, ticket.Id, currentUserId, now))
                        .ToList());
                    AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_CREATE, AuditLogConstants.ACTION_TYPE_CREATE,
                        $"Giao {plan.NewSubmissionIds.Count} văn bản nhập liệu cho {assigneeFullName}, phiếu #{ticket.Id}, dự án {access.Project.Name}",
                        null, new { ticket.Id, ticket.Role, ticket.AssigneeUserId, plan.Nodes, SubmissionIds = plan.NewSubmissionIds });
                }
                else
                {
                    var ownershipTicket = plan.OwnershipTicketId == null ? null : await _assignmentRepository.FindTicketByIdAsync(plan.OwnershipTicketId.Value);
                    if (ownershipTicket == null)
                    {
                        ownershipTicket = AssignmentTicket.CreateManual(projectId, documentTypeId, plan.AssigneeUserId, RoleConstants.ROLE_QA,
                            plan.NewSubmissionIds.Count, null, currentUserId, now);
                        _assignmentRepository.AddTicket(ownershipTicket);
                        await _unitOfWork.SaveChangesAsync();
                    }
                    else
                    {
                        ownershipTicket.AddDocuments(plan.NewSubmissionIds.Count, currentUserId, now);
                    }
                    ticket = ownershipTicket;
                    _assignmentRepository.AddTicketItems(plan.NewOwnedNodes.Select(node => AssignmentTicketItem.Create(ticket.Id, node.Box, node.ProfileRange)).ToList());

                    int? qaBatchId = null;
                    if (plan.NewSubmissionIds.Count > 0)
                    {
                        var qaBatch = await _assignmentRepository.FindOpenQaBatchAsync(projectId, documentTypeId, plan.AssigneeUserId, plan.NewSubmissionIds.Count);
                        if (qaBatch == null)
                        {
                            qaBatch = QaTicket.CreateFull(projectId, documentTypeId, plan.AssigneeUserId, plan.NewSubmissionIds.Count, currentUserId, now);
                            _assignmentRepository.AddQaTicket(qaBatch);
                            await _unitOfWork.SaveChangesAsync();
                        }
                        else
                        {
                            qaBatch.AddDocuments(plan.NewSubmissionIds.Count, currentUserId, now);
                        }
                        qaBatchId = qaBatch.Id;
                        await _assignmentRepository.AddHoldersAsync(plan.NewSubmissionIds
                            .Select(submissionId => SubmissionUser.Create(submissionId, projectId, documentTypeId, RoleConstants.ROLE_QA, plan.AssigneeUserId,
                                qaBatch.Id, currentUserId, now))
                            .ToList());
                    }
                    AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_CREATE, AuditLogConstants.ACTION_TYPE_CREATE,
                        $"Giao QA {assigneeFullName} phụ trách {plan.NewOwnedNodes.Count} hộp / hồ sơ, {plan.NewSubmissionIds.Count} văn bản đã kiểm, phiếu #{ticket.Id}",
                        null, new { ticket.Id, ticket.Role, ticket.AssigneeUserId, plan.NewOwnedNodes, QaTicketId = qaBatchId, SubmissionIds = plan.NewSubmissionIds });
                }
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_ASSIGNED, projectId, documentTypeId, plan.AssigneeUserId, null,
                    plan.NewSubmissionIds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Assign)}, projectId={projectId}, documentTypeId={documentTypeId}, assigneeUserId={dto.AssigneeUserId}");
                await transaction.RollbackAsync();
                throw;
            }

            return await _assignmentQuery.FindTicketById(ticket.Id)
                ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
        }

        // Số văn bản / hộp / hồ sơ chưa giao của cặp để chia nhiều người, và cặp có dùng được đơn vị hộp / hồ sơ không
        public async Task<BulkAssignmentSummaryDto> FindBulkSummary(int projectId, int documentTypeId, FindBulkAssignmentSummaryDto dto)
        {
            _logger.LogInformation($"{nameof(FindBulkSummary)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), false);
            var pool = await _assignmentDomainService.FindBulkPoolAsync(access, dto.Role);
            return new BulkAssignmentSummaryDto
            {
                Role = pool.Role,
                AvailableDocuments = pool.CandidateRows.Count,
                AvailableBoxes = pool.AvailableBoxes,
                AvailableProfiles = pool.AvailableProfiles,
                InPoolDocuments = pool.InPoolDocuments,
                CanUseBox = pool.CanUseBox,
                CanUseProfile = pool.CanUseProfile,
            };
        }

        // Xem trước chia văn bản chưa giao cho nhiều người: phần của từng người, lý do chặn, cảnh báo và mã xem trước
        public async Task<BulkAssignmentPreviewDto> PreviewBulk(int projectId, int documentTypeId, BulkAssignmentRequestDto dto)
        {
            _logger.LogInformation($"{nameof(PreviewBulk)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), true);
            var plan = await _assignmentDomainService.PlanBulkAsync(access, dto.Role, dto.Unit, dto.Mode,
                dto.Assignees.Select(assignee => new BulkAssignee(assignee.UserId, assignee.Quantity)).ToList());

            var userIds = plan.Persons.Select(person => person.UserId).ToList();
            var fullNames = await _assignmentQuery.FindFullNames(userIds);
            var activeTicketIds = plan.Pool.Role == RoleConstants.ROLE_DATA
                ? await _assignmentQuery.FindActiveTicketIds(projectId, documentTypeId, RoleConstants.ROLE_DATA, userIds)
                : [];
            Dictionary<string, string> qaBatchLabels = [];
            if (plan.Pool.Role == RoleConstants.ROLE_QA)
            {
                foreach (var person in plan.Persons.Where(person => person.Rows.Count > 0))
                {
                    var openBatch = await _assignmentRepository.FindOpenQaBatchAsync(projectId, documentTypeId, person.UserId, 1);
                    qaBatchLabels[person.UserId] = openBatch == null
                        ? AssignmentConst.BULK_QA_BATCH_NEW_LABEL
                        : string.Format(AssignmentConst.BULK_QA_BATCH_OPEN_FORMAT, openBatch.Id);
                }
            }

            var blockErrors = AssignmentDomainService.ResolveBulkBlockErrors(plan);
            List<string> warnings = [];
            if (plan.SkippedSameAsEntry > 0)
            {
                warnings.Add(string.Format(AssignmentConst.BULK_SAME_AS_ENTRY_WARNING_FORMAT, plan.SkippedSameAsEntry));
            }
            if (plan.Pool.DoneDocuments > 0)
            {
                warnings.Add(string.Format(AssignmentConst.DONE_DOCUMENTS_WARNING_FORMAT, plan.Pool.DoneDocuments));
            }
            var estimatedSpeedPersons = plan.Persons.Count(person => person.Speed != null && AssignmentConst.ESTIMATED_SPEED_SOURCES.Contains(person.Speed.Source));
            if (estimatedSpeedPersons > 0)
            {
                warnings.Add(string.Format(AssignmentConst.BY_PROGRESS_ESTIMATED_WARNING_FORMAT, estimatedSpeedPersons));
            }
            return new BulkAssignmentPreviewDto
            {
                Role = plan.Pool.Role,
                AvailableDocuments = plan.Pool.CandidateRows.Count,
                AvailableBoxes = plan.Pool.AvailableBoxes,
                AvailableProfiles = plan.Pool.AvailableProfiles,
                InPoolDocuments = plan.Pool.InPoolDocuments,
                CanUseBox = plan.Pool.CanUseBox,
                CanUseProfile = plan.Pool.CanUseProfile,
                Persons = plan.Persons
                    .Select(person => new BulkAssignmentPersonDto
                    {
                        UserId = person.UserId,
                        FullName = fullNames.GetValueOrDefault(person.UserId),
                        Documents = person.Rows.Count,
                        Boxes = person.Rows.Where(row => row.Box.Trim().Length > 0).Select(row => AssignmentDomainService.ToMatchKey(row.Box)).Distinct().Count(),
                        Profiles = person.Rows.Where(row => row.ProfileRange.Trim().Length > 0)
                            .Select(row => AssignmentDomainService.ToNodeKey(row.Box, row.ProfileRange)).Distinct().Count(),
                        Units = person.Units,
                        RangeLabel = person.RangeLabel,
                        ExistingActiveTicketId = activeTicketIds.TryGetValue(person.UserId, out var ticketId) ? ticketId : null,
                        QaBatchLabel = qaBatchLabels.GetValueOrDefault(person.UserId),
                        OverLimit = person.OverLimit,
                        // Năng suất NONE chỉ để so sánh nội bộ, không trả số cho màn hình
                        DocumentsPerDay = person.Speed == null || person.Speed.Source == AssignmentConst.SPEED_SOURCE_NONE
                            ? null
                            : Math.Round(person.Speed.DocumentsPerDay, 1),
                        SpeedSource = person.Speed?.Source,
                        ExpectedFinishDays = person.Speed == null || person.Speed.Source == AssignmentConst.SPEED_SOURCE_NONE
                            ? null
                            : Math.Round(person.Speed.BacklogDays + person.Rows.Count / person.Speed.DocumentsPerDay, 1),
                    })
                    .ToList(),
                UnassignedDocuments = plan.UnassignedDocuments,
                SkippedSameAsEntry = plan.SkippedSameAsEntry,
                CanSave = blockErrors.Count == 0,
                BlockReasons = blockErrors.Select(error => error.Message).ToList(),
                Warnings = warnings,
                PreviewToken = plan.PreviewToken,
            };
        }

        // Giao văn bản chưa giao cho nhiều người một lượt: Data mỗi người một phiếu mới, QA thêm vào đợt đang mở rồi mở đợt mới
        public async Task<BulkAssignmentResultDto> AssignBulk(int projectId, int documentTypeId, BulkAssignmentRequestDto dto)
        {
            _logger.LogInformation($"{nameof(AssignBulk)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, currentUserId, true);
            var assignees = dto.Assignees.Select(assignee => new BulkAssignee(assignee.UserId, assignee.Quantity)).ToList();
            var fullNames = await _assignmentQuery.FindFullNames(assignees.Select(assignee => assignee.UserId).ToList());
            var now = GetVietnamTime();
            var result = new BulkAssignmentResultDto { Role = dto.Role };

            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Khoá cặp rồi mới tính lại phương án, để phương án lúc ghi đúng với dữ liệu không ai đổi được nữa
                await _assignmentRepository.LockPairAsync(projectId, documentTypeId);
                var plan = await _assignmentDomainService.PlanBulkAsync(access, dto.Role, dto.Unit, dto.Mode, assignees);
                if (plan.PreviewToken != dto.PreviewToken)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorBulkPlanChanged);
                }
                var firstError = AssignmentDomainService.ResolveBulkBlockErrors(plan).FirstOrDefault();
                if (firstError != null)
                {
                    throw firstError;
                }

                var persons = plan.Persons.Where(person => person.Rows.Count > 0).ToList();
                List<SubmissionUser> holders = [];
                if (plan.Pool.Role == RoleConstants.ROLE_DATA)
                {
                    var tickets = persons
                        .Select(person => AssignmentTicket.CreateManual(projectId, documentTypeId, person.UserId, RoleConstants.ROLE_DATA,
                            person.Rows.Count, null, currentUserId, now))
                        .ToList();
                    tickets.ForEach(_assignmentRepository.AddTicket);
                    await _unitOfWork.SaveChangesAsync();

                    for (var index = 0; index < persons.Count; index++)
                    {
                        var person = persons[index];
                        var ticket = tickets[index];
                        var fullName = fullNames.GetValueOrDefault(person.UserId) ?? person.UserId;
                        var nodes = person.Rows
                            .DistinctBy(row => AssignmentDomainService.ToNodeKey(row.Box, row.ProfileRange))
                            .Select(row => new AssignmentNode(row.Box, row.ProfileRange))
                            .ToList();
                        var submissionIds = person.Rows.Select(row => row.SubmissionId).ToList();
                        _assignmentRepository.AddTicketItems(nodes.Select(node => AssignmentTicketItem.Create(ticket.Id, node.Box, node.ProfileRange)).ToList());
                        holders.AddRange(submissionIds.Select(submissionId =>
                            SubmissionUser.CreateEntry(submissionId, projectId, documentTypeId, person.UserId, ticket.Id, currentUserId, now)));
                        AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_CREATE, AuditLogConstants.ACTION_TYPE_CREATE,
                            $"Chia nhiều người: giao {submissionIds.Count} văn bản nhập liệu cho {fullName}, phiếu #{ticket.Id}, dự án {access.Project.Name}",
                            null, new { ticket.Id, ticket.Role, ticket.AssigneeUserId, Nodes = nodes, SubmissionIds = submissionIds });
                        result.Persons.Add(new BulkAssignedPersonDto
                        {
                            UserId = person.UserId,
                            FullName = fullName,
                            Documents = submissionIds.Count,
                            AssignmentTicketId = ticket.Id,
                        });
                    }
                }
                else
                {
                    foreach (var person in persons)
                    {
                        var fullName = fullNames.GetValueOrDefault(person.UserId) ?? person.UserId;
                        var submissionIds = person.Rows.Select(row => row.SubmissionId).ToList();
                        List<int> qaTicketIds = [];
                        // Thêm vào đợt đang mở tới trần đợt, phần còn lại mở đợt mới
                        var openBatch = await _assignmentRepository.FindOpenQaBatchAsync(projectId, documentTypeId, person.UserId, 1);
                        var assignedCount = 0;
                        while (assignedCount < submissionIds.Count)
                        {
                            QaTicket qaBatch;
                            int batchCount;
                            if (openBatch != null)
                            {
                                batchCount = Math.Min(submissionIds.Count - assignedCount, QaAssignmentConst.TICKET_MAX_DOCUMENTS - openBatch.DocumentCount);
                                openBatch.AddDocuments(batchCount, currentUserId, now);
                                qaBatch = openBatch;
                                openBatch = null;
                            }
                            else
                            {
                                batchCount = Math.Min(submissionIds.Count - assignedCount, QaAssignmentConst.TICKET_MAX_DOCUMENTS);
                                qaBatch = QaTicket.CreateFull(projectId, documentTypeId, person.UserId, batchCount, currentUserId, now);
                                _assignmentRepository.AddQaTicket(qaBatch);
                                await _unitOfWork.SaveChangesAsync();
                            }
                            holders.AddRange(submissionIds.Skip(assignedCount).Take(batchCount).Select(submissionId =>
                                SubmissionUser.Create(submissionId, projectId, documentTypeId, RoleConstants.ROLE_QA, person.UserId, qaBatch.Id, currentUserId, now)));
                            qaTicketIds.Add(qaBatch.Id);
                            assignedCount += batchCount;
                        }
                        AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_CREATE, AuditLogConstants.ACTION_TYPE_CREATE,
                            $"Chia nhiều người: giao QA {fullName} {submissionIds.Count} văn bản đã kiểm, đợt #{string.Join(", #", qaTicketIds)}, dự án {access.Project.Name}",
                            null, new { QaUserId = person.UserId, QaTicketIds = qaTicketIds, SubmissionIds = submissionIds });
                        result.Persons.Add(new BulkAssignedPersonDto
                        {
                            UserId = person.UserId,
                            FullName = fullName,
                            Documents = submissionIds.Count,
                            QaTicketIds = qaTicketIds,
                        });
                    }
                }
                await _assignmentRepository.AddHoldersAsync(holders);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                result.UnassignedDocuments = plan.UnassignedDocuments;
                foreach (var assigneeHolders in holders.GroupBy(holder => holder.UserId))
                {
                    await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_ASSIGNED, projectId, documentTypeId, assigneeHolders.Key, null,
                        assigneeHolders.Select(holder => holder.SubmissionId).ToList());
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(AssignBulk)}, projectId={projectId}, documentTypeId={documentTypeId}");
                await transaction.RollbackAsync();
                throw;
            }

            result.AssignedDocuments = result.Persons.Sum(person => person.Documents);
            result.AssignmentTicketIds = result.Persons.Where(person => person.AssignmentTicketId != null).Select(person => person.AssignmentTicketId!.Value).ToList();
            result.QaTicketIds = result.Persons.SelectMany(person => person.QaTicketIds).Distinct().ToList();
            return result;
        }

        public async Task<ViewAssignmentTicketDto> FindTicketById(int projectId, int documentTypeId, int ticketId)
        {
            _logger.LogInformation($"{nameof(FindTicketById)}, projectId={projectId}, documentTypeId={documentTypeId}, ticketId={ticketId}");
            await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), false);
            var ticket = await _assignmentQuery.FindTicketById(ticketId);
            if (ticket == null || ticket.ProjectId != projectId || ticket.DocumentTypeId != documentTypeId)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
            }
            return ticket;
        }

        // Danh sách phiếu của cặp lọc theo vai trò / người nhận / trạng thái; Leader của cặp thấy mọi phiếu của cặp
        public async Task<BaseResponsePagingDto<ViewAssignmentTicketDto>> FindTicketPaging(int projectId, int documentTypeId, FindPagingAssignmentTicketDto dto)
        {
            _logger.LogInformation($"{nameof(FindTicketPaging)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > AssignmentConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {AssignmentConst.MAX_PAGE_SIZE}");
            }
            if (!string.IsNullOrEmpty(dto.Role))
            {
                AssignmentDomainService.EnsureAssignableRole(dto.Role);
            }
            await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, getCurrentUserId(), false);
            return await _assignmentQuery.FindTicketPaging(projectId, documentTypeId, dto);
        }

        // Thu hồi văn bản nhập liệu chưa kiểm của một người (theo phiếu hoặc theo hộp / hồ sơ), văn bản về "chưa giao"
        public async Task<AssignmentChangeResultDto> Revoke(int projectId, int documentTypeId, RevokeAssignmentDto dto)
        {
            _logger.LogInformation($"{nameof(Revoke)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, currentUserId, true);
            var items = dto.Items?.Select(item => new AssignmentItem(item.Box, item.ProfileRange)).ToList();
            var now = GetVietnamTime();

            var result = new AssignmentChangeResultDto();
            List<SampleReadyDto> readyTickets;
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _assignmentRepository.LockPairAsync(projectId, documentTypeId);
                var plan = await _assignmentDomainService.PlanRevokeAsync(access, dto.TicketId, dto.AssigneeUserId, items);
                var holderFullName = (await _assignmentQuery.FindFullNames([plan.HolderUserId])).GetValueOrDefault(plan.HolderUserId) ?? plan.HolderUserId;
                // Phiếu chấm mẫu đang chấm / đang bị trả chặn 362; phiếu chờ bốc mẫu bị huỷ, tạo lại khi phiếu còn lại kiểm xong hết
                var cancelledSampleTickets = await _assignmentDomainService.ReleaseSampleTicketsForChangeAsync(plan.Tickets, currentUserId, now);

                // Xoá có điều kiện chưa kiểm: văn bản vừa được kiểm giữa lúc lập kế hoạch và lúc xoá thì ở lại người cũ, phiếu chỉ giảm số xoá thật
                List<(AssignmentTicket Ticket, int RevokedCount, List<int> SubmissionIds)> revokedTickets = [];
                foreach (var ticket in plan.Tickets)
                {
                    var submissionIds = plan.Rows.Where(row => row.TicketId == ticket.Id).Select(row => row.SubmissionId).ToList();
                    var revokedCount = await _assignmentRepository.DeleteUnfinishedHoldersAsync(RoleConstants.ROLE_DATA, plan.HolderUserId, submissionIds);
                    if (revokedCount == 0)
                    {
                        continue;
                    }
                    ticket.DecreaseDocuments(revokedCount, currentUserId, now);
                    result.AffectedDocuments += revokedCount;
                    revokedTickets.Add((ticket, revokedCount, submissionIds));
                }
                if (result.AffectedDocuments == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorNothingToRevoke);
                }
                await _unitOfWork.SaveChangesAsync();

                foreach (var (ticket, revokedCount, submissionIds) in revokedTickets)
                {
                    if (ticket.Status == AssignmentConst.STATUS_CANCELLED)
                    {
                        result.CancelledTicketIds.Add(ticket.Id);
                    }
                    else if (await _assignmentDomainService.TryMarkDoneAsync(ticket, access.Project.IsQaEnabled, now))
                    {
                        result.DoneTicketIds.Add(ticket.Id);
                    }
                    AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_REVOKE, AuditLogConstants.ACTION_TYPE_DELETE,
                        $"Thu hồi {revokedCount} văn bản nhập liệu chưa kiểm của {holderFullName}, phiếu #{ticket.Id}",
                        new { ticket.Id, ticket.Role, ticket.AssigneeUserId, SelectedSubmissionIds = submissionIds },
                        new { RevokedCount = revokedCount, ticket.DocumentCount });
                }
                await _unitOfWork.SaveChangesAsync();
                await AuditSampleTicketChangesAsync([], cancelledSampleTickets, "thu hồi văn bản của phiếu nhập liệu");
                readyTickets = await CreateSampleWaitingAfterChangeAsync(access, revokedTickets.Select(revokedTicket => revokedTicket.Ticket).ToList(), currentUserId, now);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_REVOKED, projectId, documentTypeId, plan.HolderUserId,
                    RoleConstants.ROLE_DATA, revokedTickets.SelectMany(revokedTicket => revokedTicket.SubmissionIds).ToList());
                await NotifySampleReadyAsync(readyTickets);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Revoke)}, projectId={projectId}, documentTypeId={documentTypeId}, ticketId={dto.TicketId}");
                await transaction.RollbackAsync();
                throw;
            }
            return result;
        }

        // Chuyển văn bản nhập liệu chưa kiểm của A sang phiếu mới của B; văn bản đã kiểm / đang bị trả ở lại A
        public async Task<AssignmentChangeResultDto> Transfer(int projectId, int documentTypeId, TransferAssignmentDto dto)
        {
            _logger.LogInformation($"{nameof(Transfer)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, currentUserId, true);
            var items = dto.Items?.Select(item => new AssignmentItem(item.Box, item.ProfileRange)).ToList();
            var fullNames = await _assignmentQuery.FindFullNames([dto.FromUserId, dto.ToUserId]);
            var fromFullName = fullNames.GetValueOrDefault(dto.FromUserId) ?? dto.FromUserId;
            var toFullName = fullNames.GetValueOrDefault(dto.ToUserId) ?? dto.ToUserId;
            var now = GetVietnamTime();

            var result = new AssignmentChangeResultDto();
            AssignmentTicket newTicket;
            List<SampleReadyDto> readyTickets;
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _assignmentRepository.LockPairAsync(projectId, documentTypeId);
                var plan = await _assignmentDomainService.PlanTransferAsync(access, dto.FromUserId, dto.ToUserId, dto.TicketId, items);
                var cancelledSampleTickets = await _assignmentDomainService.ReleaseSampleTicketsForChangeAsync(plan.Tickets, currentUserId, now);

                newTicket = AssignmentTicket.CreateManual(projectId, documentTypeId, dto.ToUserId, RoleConstants.ROLE_DATA, plan.Rows.Count, dto.TicketId, currentUserId, now);
                _assignmentRepository.AddTicket(newTicket);
                await _unitOfWork.SaveChangesAsync();
                _assignmentRepository.AddTicketItems(plan.Rows
                    .DistinctBy(row => AssignmentDomainService.ToNodeKey(row.Box, row.ProfileRange))
                    .Select(row => AssignmentTicketItem.Create(newTicket.Id, row.Box, row.ProfileRange))
                    .ToList());

                // Xoá dòng của A có điều kiện chưa kiểm rồi mới tạo dòng của B (unique một người giữ / văn bản); lệch số = có văn bản vừa được kiểm → 812
                List<(AssignmentTicket Ticket, int TransferredCount)> sourceTickets = [];
                foreach (var ticket in plan.Tickets)
                {
                    var submissionIds = plan.Rows.Where(row => row.TicketId == ticket.Id).Select(row => row.SubmissionId).ToList();
                    var transferredCount = await _assignmentRepository.DeleteUnfinishedHoldersAsync(RoleConstants.ROLE_DATA, dto.FromUserId, submissionIds);
                    ticket.DecreaseDocuments(transferredCount, currentUserId, now);
                    result.AffectedDocuments += transferredCount;
                    sourceTickets.Add((ticket, transferredCount));
                }
                if (result.AffectedDocuments != plan.Rows.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorAssignmentConflict);
                }
                await _assignmentRepository.AddHoldersAsync(plan.Rows
                    .Select(row => SubmissionUser.CreateEntry(row.SubmissionId, projectId, documentTypeId, dto.ToUserId, newTicket.Id, currentUserId, now))
                    .ToList());
                await _unitOfWork.SaveChangesAsync();

                foreach (var (ticket, transferredCount) in sourceTickets)
                {
                    if (ticket.Status == AssignmentConst.STATUS_CANCELLED)
                    {
                        result.CancelledTicketIds.Add(ticket.Id);
                    }
                    else if (await _assignmentDomainService.TryMarkDoneAsync(ticket, access.Project.IsQaEnabled, now))
                    {
                        result.DoneTicketIds.Add(ticket.Id);
                    }
                    AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_TRANSFER, AuditLogConstants.ACTION_TYPE_UPDATE,
                        $"Chuyển {transferredCount} văn bản chưa kiểm từ {fromFullName} sang {toFullName}, phiếu #{ticket.Id} → #{newTicket.Id}",
                        new { ticket.Id, AssigneeUserId = dto.FromUserId, SubmissionIds = plan.Rows.Where(row => row.TicketId == ticket.Id).Select(row => row.SubmissionId) },
                        new { NewTicketId = newTicket.Id, AssigneeUserId = dto.ToUserId, TransferredCount = transferredCount, ticket.DocumentCount });
                }
                await _unitOfWork.SaveChangesAsync();
                await AuditSampleTicketChangesAsync([], cancelledSampleTickets, "chuyển văn bản của phiếu nhập liệu");
                readyTickets = await CreateSampleWaitingAfterChangeAsync(access, sourceTickets.Select(sourceTicket => sourceTicket.Ticket).ToList(), currentUserId, now);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                // Người nhận được báo văn bản chuyển tới, người bị chuyển đi được báo văn bản bị rút
                var transferredSubmissionIds = plan.Rows.Select(row => row.SubmissionId).ToList();
                await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_TRANSFERRED, projectId, documentTypeId, dto.ToUserId, RoleConstants.ROLE_DATA,
                    transferredSubmissionIds);
                await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_REVOKED, projectId, documentTypeId, dto.FromUserId, RoleConstants.ROLE_DATA,
                    transferredSubmissionIds);
                await NotifySampleReadyAsync(readyTickets);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(Transfer)}, projectId={projectId}, documentTypeId={documentTypeId}, fromUserId={dto.FromUserId}, toUserId={dto.ToUserId}");
                await transaction.RollbackAsync();
                throw;
            }

            result.NewTicket = await _assignmentQuery.FindTicketById(newTicket.Id);
            return result;
        }

        // Thu hồi phụ trách QA (cả phiếu hoặc một phần nút) cùng văn bản chưa đạt của QA đó trong các nút bị lấy, văn bản về "chưa giao"
        public async Task<AssignmentChangeResultDto> RevokeQaOwnership(int projectId, int documentTypeId, RevokeQaOwnershipDto dto)
        {
            _logger.LogInformation($"{nameof(RevokeQaOwnership)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, currentUserId, true);
            var items = dto.Items?.Select(item => new AssignmentItem(item.Box, item.ProfileRange)).ToList();
            var now = GetVietnamTime();

            var result = new AssignmentChangeResultDto();
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _assignmentRepository.LockPairAsync(projectId, documentTypeId);
                var plan = await _assignmentDomainService.PlanQaRevokeAsync(access, dto.TicketId, items);
                var ownership = plan.Ownership;
                var holderFullName = (await _assignmentQuery.FindFullNames([ownership.AssigneeUserId])).GetValueOrDefault(ownership.AssigneeUserId) ?? ownership.AssigneeUserId;

                result.AffectedDocuments = await _assignmentDomainService.ReleaseQaOwnershipAsync(plan, currentUserId, now);
                if (ownership.Status == AssignmentConst.STATUS_CANCELLED)
                {
                    result.CancelledTicketIds.Add(ownership.Id);
                }
                AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_REVOKE, AuditLogConstants.ACTION_TYPE_DELETE,
                    $"Thu hồi phụ trách QA {plan.RemovedItems.Count} nút, {result.AffectedDocuments} văn bản chưa đạt của {holderFullName}",
                    new { ownership.Id, ownership.Role, ownership.AssigneeUserId, RemovedItems = plan.RemovedItems.Select(item => new { item.Box, item.ProfileRange }),
                        SubmissionIds = plan.UnfinishedRows.Select(row => row.SubmissionId) },
                    new { RevokedCount = result.AffectedDocuments, plan.IsAllNodesRemoved });
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                // Chỉ lấy lại nút mà không rút văn bản nào thì không báo
                if (result.AffectedDocuments > 0)
                {
                    await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_REVOKED, projectId, documentTypeId, ownership.AssigneeUserId,
                        RoleConstants.ROLE_QA, plan.UnfinishedRows.Select(row => row.SubmissionId).ToList());
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(RevokeQaOwnership)}, projectId={projectId}, documentTypeId={documentTypeId}, ticketId={dto.TicketId}");
                await transaction.RollbackAsync();
                throw;
            }
            return result;
        }

        // Chuyển phụ trách QA (cả phiếu hoặc một phần nút) từ Q1 sang Q2, văn bản chưa đạt vào đợt mở của Q2; văn bản đã đạt ở lại Q1
        public async Task<AssignmentChangeResultDto> TransferQaOwnership(int projectId, int documentTypeId, TransferQaOwnershipDto dto)
        {
            _logger.LogInformation($"{nameof(TransferQaOwnership)}, projectId={projectId}, documentTypeId={documentTypeId}, dto={JsonSerializer.Serialize(dto)}");
            var currentUserId = getCurrentUserId();
            var access = await _projectMemberDomainService.EnsureCanManageAsync(projectId, documentTypeId, currentUserId, true);
            var items = dto.Items?.Select(item => new AssignmentItem(item.Box, item.ProfileRange)).ToList();
            var now = GetVietnamTime();

            var result = new AssignmentChangeResultDto();
            AssignmentTicket targetOwnership;
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _assignmentRepository.LockPairAsync(projectId, documentTypeId);
                var plan = await _assignmentDomainService.PlanQaTransferAsync(access, dto.TicketId, dto.ToUserId, items);
                var sourceOwnership = plan.Ownership;
                var fullNames = await _assignmentQuery.FindFullNames([sourceOwnership.AssigneeUserId, dto.ToUserId]);
                var fromFullName = fullNames.GetValueOrDefault(sourceOwnership.AssigneeUserId) ?? sourceOwnership.AssigneeUserId;
                var toFullName = fullNames.GetValueOrDefault(dto.ToUserId) ?? dto.ToUserId;

                // Xoá dòng của Q1 trước khi tạo dòng của Q2 (unique một người giữ QA / văn bản); lệch số = có văn bản vừa đạt → 812
                result.AffectedDocuments = await _assignmentDomainService.ReleaseQaOwnershipAsync(plan, currentUserId, now);
                if (result.AffectedDocuments != plan.UnfinishedRows.Count)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorAssignmentConflict);
                }
                if (sourceOwnership.Status == AssignmentConst.STATUS_CANCELLED)
                {
                    result.CancelledTicketIds.Add(sourceOwnership.Id);
                }

                // Q2 đã phụ trách ở cặp thì gộp nút vào phiếu đó, chưa có thì tạo phụ trách mới trỏ về phụ trách gốc
                var existingOwnership = plan.TargetOwnershipTicketId == null ? null : await _assignmentRepository.FindTicketByIdAsync(plan.TargetOwnershipTicketId.Value);
                if (existingOwnership == null)
                {
                    targetOwnership = AssignmentTicket.CreateManual(projectId, documentTypeId, dto.ToUserId, RoleConstants.ROLE_QA,
                        result.AffectedDocuments, sourceOwnership.Id, currentUserId, now);
                    _assignmentRepository.AddTicket(targetOwnership);
                    await _unitOfWork.SaveChangesAsync();
                }
                else
                {
                    targetOwnership = existingOwnership;
                    targetOwnership.AddDocuments(result.AffectedDocuments, currentUserId, now);
                }
                var targetOwnershipId = targetOwnership.Id;
                _assignmentRepository.AddTicketItems(plan.RemovedItems
                    .Select(item => AssignmentTicketItem.Create(targetOwnershipId, item.Box, item.ProfileRange ?? ""))
                    .ToList());

                int? qaBatchId = null;
                if (result.AffectedDocuments > 0)
                {
                    var qaBatch = await _assignmentRepository.FindOpenQaBatchAsync(projectId, documentTypeId, dto.ToUserId, result.AffectedDocuments);
                    if (qaBatch == null)
                    {
                        qaBatch = QaTicket.CreateFull(projectId, documentTypeId, dto.ToUserId, result.AffectedDocuments, currentUserId, now);
                        _assignmentRepository.AddQaTicket(qaBatch);
                        await _unitOfWork.SaveChangesAsync();
                    }
                    else
                    {
                        qaBatch.AddDocuments(result.AffectedDocuments, currentUserId, now);
                    }
                    qaBatchId = qaBatch.Id;
                    await _assignmentRepository.AddHoldersAsync(plan.UnfinishedRows
                        .Select(row => SubmissionUser.Create(row.SubmissionId, projectId, documentTypeId, RoleConstants.ROLE_QA, dto.ToUserId,
                            qaBatch.Id, currentUserId, now))
                        .ToList());
                }
                AddAuditLog(AuditLogConstants.ACTION_ASSIGNMENT_TRANSFER, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Chuyển phụ trách QA {plan.RemovedItems.Count} nút, {result.AffectedDocuments} văn bản chưa đạt từ {fromFullName} sang {toFullName}",
                    new { sourceOwnership.Id, sourceOwnership.AssigneeUserId, RemovedItems = plan.RemovedItems.Select(item => new { item.Box, item.ProfileRange }),
                        SubmissionIds = plan.UnfinishedRows.Select(row => row.SubmissionId) },
                    new { OwnershipTicketId = targetOwnershipId, AssigneeUserId = dto.ToUserId, QaTicketId = qaBatchId, TransferredCount = result.AffectedDocuments });
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();
                // Chỉ chuyển nút mà không có văn bản chưa đạt thì không báo; QA nhận được báo văn bản chuyển tới, QA cũ được báo văn bản bị rút
                if (result.AffectedDocuments > 0)
                {
                    var transferredSubmissionIds = plan.UnfinishedRows.Select(row => row.SubmissionId).ToList();
                    await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_TRANSFERRED, projectId, documentTypeId, dto.ToUserId, RoleConstants.ROLE_QA,
                        transferredSubmissionIds);
                    await NotifyTicketChangedAsync(NotificationConst.TYPE_TICKET_REVOKED, projectId, documentTypeId, sourceOwnership.AssigneeUserId,
                        RoleConstants.ROLE_QA, transferredSubmissionIds);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"{nameof(TransferQaOwnership)}, projectId={projectId}, documentTypeId={documentTypeId}, ticketId={dto.TicketId}, toUserId={dto.ToUserId}");
                await transaction.RollbackAsync();
                throw;
            }

            result.NewTicket = await _assignmentQuery.FindTicketById(targetOwnership.Id);
            return result;
        }

        public async Task<BaseResponsePagingDto<GetListMyAssignmentDto>> FindMyAssignments(FindMyAssignmentDto dto)
        {
            _logger.LogInformation($"{nameof(FindMyAssignments)}, dto={JsonSerializer.Serialize(dto)}");
            if (dto.PageSize <= 0 || dto.PageSize > AssignmentConst.MAX_PAGE_SIZE)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"pageSize phải từ 1 đến {AssignmentConst.MAX_PAGE_SIZE}");
            }
            if (dto.Kind != null)
            {
                AssignmentDomainService.EnsureAssignableRole(dto.Kind);
            }
            return await _assignmentQuery.FindMyAssignments(getCurrentUserId(), dto);
        }

        // Báo một người văn bản của họ ở cặp vừa được giao / rút / chuyển, trừ chính người bấm; câu theo vai trò phiếu nếu truyền, không thì vai trò trong cặp
        // Audit phiếu chấm mẫu vừa sẵn sàng (tạo chờ / đổi QA) và phiếu chờ bị huỷ; trả phiếu sẵn sàng để báo QA sau commit (đã lưu, có Id)
        private async Task<List<SampleReadyDto>> AuditSampleTicketChangesAsync(List<QaTicket> readyTickets, List<QaTicket> cancelledTickets, string cancelReason)
        {
            foreach (var cancelledTicket in cancelledTickets)
            {
                AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_CANCEL, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Huỷ phiếu QA #{cancelledTicket.Id} chờ bốc mẫu: {cancelReason}",
                    new { cancelledTicket.Id, cancelledTicket.DataTicketId }, new { cancelledTicket.Id, cancelledTicket.Status });
            }
            if (readyTickets.Count == 0)
            {
                return [];
            }
            List<(QaTicket Ticket, string EntryUserId)> tickets = [];
            foreach (var readyTicket in readyTickets)
            {
                var dataTicket = await _assignmentRepository.FindTicketByIdAsync(readyTicket.DataTicketId!.Value)
                    ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
                tickets.Add((readyTicket, dataTicket.AssigneeUserId));
                AddAuditLog(AuditLogConstants.ACTION_QA_TICKET_WAITING, AuditLogConstants.ACTION_TYPE_UPDATE,
                    $"Phiếu QA #{readyTicket.Id} chờ bốc mẫu của phiếu nhập liệu #{dataTicket.Id} ({readyTicket.DocumentCount} văn bản), QA chấm {readyTicket.QaUserId}",
                    null, new { readyTicket.Id, readyTicket.DataTicketId, readyTicket.QaUserId, readyTicket.DocumentCount });
            }
            var entryUserNames = await _assignmentQuery.FindFullNames(tickets.Select(ticket => ticket.EntryUserId).Distinct().ToList());
            return tickets
                .Select(ticket => SubmissionAssignmentService.ToSampleReady(ticket.Ticket, ticket.EntryUserId, entryUserNames.GetValueOrDefault(ticket.EntryUserId)))
                .ToList();
        }

        // Báo QA phiếu chấm mẫu sẵn sàng bốc mẫu
        private async Task NotifySampleReadyAsync(List<SampleReadyDto> readyTickets)
        {
            foreach (var readyTicket in readyTickets)
            {
                await _notificationService.NotifyAsync(QaSampleNotification.Ready(readyTicket, getCurrentUserId()));
            }
        }

        // Sau thu hồi / chuyển: phiếu nhập liệu còn lại đã kiểm xong hết (dự án chấm mẫu) thì tạo phiếu chờ bốc mẫu
        private async Task<List<SampleReadyDto>> CreateSampleWaitingAfterChangeAsync(OperationAccess access, List<AssignmentTicket> dataTickets, string currentUserId, DateTime now)
        {
            if (!access.Project.IsQaEnabled || !await _assignmentRepository.IsQaSamplingEnabledAsync(access.Project.Id))
            {
                return [];
            }
            List<QaTicket> createdTickets = [];
            foreach (var dataTicket in dataTickets)
            {
                var createdTicket = await _assignmentDomainService.TryCreateSampleWaitingAsync(dataTicket, currentUserId, now);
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
            return await AuditSampleTicketChangesAsync(createdTickets, [], String.Empty);
        }

        private async Task NotifyTicketChangedAsync(string type, int projectId, int documentTypeId, string userId, string? recipientRole, List<int> submissionIds)
        {
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = type,
                ProjectId = projectId,
                DocumentTypeId = documentTypeId,
                UserIds = [userId],
                RecipientRole = recipientRole,
                ActorUserId = getCurrentUserId(),
                ExcludeActor = true,
                SubmissionIds = submissionIds,
            });
        }
    }
}
