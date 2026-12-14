using sh.be.domain.Module.Auth.Repositories;
using sh.be.domain.Module.Auth.Services;
using sh.be.domain.Module.Construction.Projects.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.QaAssignments.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Repositories;
using sh.be.domain.Module.Operation.ProjectMembers.Services;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Utils;
using System.Security.Cryptography;
using System.Text;

namespace sh.be.domain.Module.Operation.Assignments.Services
{
    public class AssignmentDomainService
    {
        private readonly IAssignmentRepository _assignmentRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IProjectMemberRepository _projectMemberRepository;
        private readonly QaAssignmentDomainService _qaAssignmentDomainService;

        public AssignmentDomainService(IAssignmentRepository assignmentRepository, IRoleRepository roleRepository,
            IProjectMemberRepository projectMemberRepository, QaAssignmentDomainService qaAssignmentDomainService)
        {
            _assignmentRepository = assignmentRepository;
            _roleRepository = roleRepository;
            _projectMemberRepository = projectMemberRepository;
            _qaAssignmentDomainService = qaAssignmentDomainService;
        }

        // Phiếu nhập liệu kiểm xong hết thì tạo phiếu chấm mẫu chờ bốc cho QA được phân chấm người nhập (qaUserId truyền vào khi phân công chưa lưu).
        // Không tạo khi: phiếu không còn hoạt động, đã có phiếu chấm mẫu chưa xong hoặc đã đạt, còn văn bản chưa kiểm, mọi văn bản đã QA đạt, người nhập chưa có QA
        public async Task<QaTicket?> TryCreateSampleWaitingAsync(AssignmentTicket dataTicket, string? createdBy, DateTime now, string? qaUserId = null)
        {
            if (dataTicket.Role != RoleConstants.ROLE_DATA || dataTicket.Status != AssignmentConst.STATUS_ACTIVE)
            {
                return null;
            }
            var sampleTickets = await _assignmentRepository.GetSampleTicketsByDataTicketsAsync([dataTicket.Id]);
            if (sampleTickets.Any(ticket => ticket.IsOpen() || ticket.Status == QaAssignmentConst.TICKET_STATUS_PASSED))
            {
                return null;
            }
            var documents = await _assignmentRepository.GetDataTicketDocumentsAsync(dataTicket.Id);
            if (documents.Count == 0 || documents.Any(document => document.StatusCheck != SubmissionConst.CHECKED)
                || documents.All(document => document.StatusQa == SubmissionConst.QA_PASSED))
            {
                return null;
            }
            qaUserId ??= await _assignmentRepository.FindSampleReviewerAsync(dataTicket.ProjectId, dataTicket.DocumentTypeId, dataTicket.AssigneeUserId);
            if (qaUserId == null)
            {
                return null;
            }
            var sampleTicket = QaTicket.CreateSampleWaiting(dataTicket.ProjectId, dataTicket.DocumentTypeId, qaUserId, dataTicket.Id, documents.Count, createdBy, now);
            _assignmentRepository.AddQaTicket(sampleTicket);
            return sampleTicket;
        }

        // Phiếu nhập liệu có phiếu chấm mẫu đang chấm / đang bị trả thì không thu hồi / chuyển được (362)
        public async Task EnsureSampleTicketsUnlockedAsync(List<int> dataTicketIds)
        {
            if (dataTicketIds.Count == 0)
            {
                return;
            }
            var sampleTickets = await _assignmentRepository.GetSampleTicketsByDataTicketsAsync(dataTicketIds);
            if (sampleTickets.Any(ticket => ticket.Status is QaAssignmentConst.TICKET_STATUS_ACTIVE or QaAssignmentConst.TICKET_STATUS_REJECTED))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSampleTicketLocked);
            }
        }

        // Thu hồi / chuyển phiếu nhập liệu: phiếu chấm mẫu đang chấm / đang bị trả thì chặn (362), phiếu chờ bốc thì huỷ; trả phiếu đã huỷ
        public async Task<List<QaTicket>> ReleaseSampleTicketsForChangeAsync(List<AssignmentTicket> dataTickets, string? modifiedBy, DateTime now)
        {
            var sampleTickets = (await _assignmentRepository.GetSampleTicketsByDataTicketsAsync(dataTickets.Select(ticket => ticket.Id).ToList()))
                .Where(ticket => ticket.IsOpen())
                .ToList();
            if (sampleTickets.Any(ticket => ticket.Status != QaAssignmentConst.TICKET_STATUS_WAITING))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSampleTicketLocked);
            }
            foreach (var sampleTicket in sampleTickets)
            {
                await _qaAssignmentDomainService.CancelTicketAsync(sampleTicket, modifiedBy, now);
            }
            return sampleTickets;
        }

        // Phiếu chấm mẫu chưa xong của phiếu nhập liệu không còn văn bản nào thì huỷ (văn bản chưa đạt bỏ dòng QA); trả phiếu đã huỷ
        public async Task<List<QaTicket>> CancelEmptySampleTicketsAsync(IReadOnlyCollection<int> dataTicketIds, string? modifiedBy, DateTime now)
        {
            List<QaTicket> cancelledTickets = [];
            if (dataTicketIds.Count == 0)
            {
                return cancelledTickets;
            }
            foreach (var sampleTicket in (await _assignmentRepository.GetSampleTicketsByDataTicketsAsync(dataTicketIds)).Where(ticket => ticket.IsOpen()))
            {
                if ((await _assignmentRepository.GetDataTicketDocumentsAsync(sampleTicket.DataTicketId!.Value)).Count == 0)
                {
                    await _qaAssignmentDomainService.CancelTicketAsync(sampleTicket, modifiedBy, now);
                    cancelledTickets.Add(sampleTicket);
                }
            }
            return cancelledTickets;
        }

        // Dự án chấm mẫu phân QA theo người nhập, không giao theo hộp / hồ sơ; thu hồi phụ trách cũ vẫn cho
        public async Task EnsureNotQaSamplingAsync(int projectId)
        {
            if (await _assignmentRepository.IsQaSamplingEnabledAsync(projectId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSamplingByEntryUser);
            }
        }

        // Phân QA chấm người nhập của cặp (chỉ dự án chấm mẫu): mỗi người nhập đúng một QA; qaUserId null thì bỏ phân.
        // Đổi sang chính QA đang chấm thì không tính là thay đổi; phiếu chấm mẫu đang chấm / đang bị trả giữ QA cũ
        public async Task<QaReviewerChange> ApplyQaReviewerAsync(OperationAccess access, List<string> dataUserIds, string? qaUserId, string? changedBy, DateTime now)
        {
            var distinctDataUserIds = dataUserIds.Select(id => id?.Trim() ?? String.Empty).Distinct().ToList();
            if (distinctDataUserIds.Count is 0 or > AssignmentConst.QA_REVIEWER_MAX_PER_REQUEST || distinctDataUserIds.Any(id => id.Length == 0))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mỗi lượt phân QA cho 1 đến {AssignmentConst.QA_REVIEWER_MAX_PER_REQUEST} người nhập");
            }
            access.Project.EnsureQaEnabled();
            var projectId = access.Project.Id;
            var documentTypeId = access.DocumentType.Id;
            if (!await _assignmentRepository.IsQaSamplingEnabledAsync(projectId))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSamplingDisabled);
            }
            foreach (var dataUserId in distinctDataUserIds)
            {
                if (await _assignmentRepository.FindMemberAsync(projectId, documentTypeId, dataUserId, RoleConstants.ROLE_DATA) == null)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorAssigneeNotMember);
                }
            }
            if (qaUserId != null && await _assignmentRepository.FindActiveMemberAsync(projectId, documentTypeId, qaUserId, RoleConstants.ROLE_QA) == null)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorAssigneeNotMember);
            }

            await _assignmentRepository.LockPairAsync(projectId, documentTypeId);
            var assignmentsByDataUserId = (await _assignmentRepository.GetReviewerAssignmentsAsync(projectId, documentTypeId, distinctDataUserIds))
                .ToDictionary(assignment => assignment.DataUserId);
            List<string> assignedDataUserIds = [];
            List<string> unassignedDataUserIds = [];
            var unchangedCount = 0;
            foreach (var dataUserId in distinctDataUserIds)
            {
                assignmentsByDataUserId.TryGetValue(dataUserId, out var assignment);
                if (qaUserId == null)
                {
                    if (assignment == null)
                    {
                        unchangedCount++;
                        continue;
                    }
                    assignment.Remove(changedBy, now);
                    unassignedDataUserIds.Add(dataUserId);
                }
                else if (assignment == null)
                {
                    _assignmentRepository.AddReviewerAssignment(QaReviewerAssignment.Create(projectId, documentTypeId, dataUserId, qaUserId, changedBy, now));
                    assignedDataUserIds.Add(dataUserId);
                }
                else if (assignment.ChangeQa(qaUserId, changedBy, now))
                {
                    assignedDataUserIds.Add(dataUserId);
                }
                else
                {
                    unchangedCount++;
                }
            }

            // Phiếu chờ bốc mẫu đi theo phân công mới: đổi sang QA mới, hoặc huỷ khi bỏ phân; phiếu nhập liệu đã kiểm xong mà chưa có phiếu chấm mẫu thì tạo
            List<QaTicket> readyTickets = [];
            List<QaTicket> cancelledTickets = [];
            foreach (var dataUserId in unassignedDataUserIds)
            {
                foreach (var waitingTicket in await _assignmentRepository.GetWaitingSampleTicketsOfEntryUserAsync(projectId, documentTypeId, dataUserId))
                {
                    waitingTicket.Cancel(changedBy, now);
                    cancelledTickets.Add(waitingTicket);
                }
            }
            foreach (var dataUserId in assignedDataUserIds)
            {
                foreach (var waitingTicket in await _assignmentRepository.GetWaitingSampleTicketsOfEntryUserAsync(projectId, documentTypeId, dataUserId))
                {
                    if (waitingTicket.ChangeWaitingQa(qaUserId!, changedBy, now))
                    {
                        readyTickets.Add(waitingTicket);
                    }
                }
                foreach (var dataTicket in await _assignmentRepository.GetActiveDataTicketsAsync(projectId, documentTypeId, dataUserId))
                {
                    var createdTicket = await TryCreateSampleWaitingAsync(dataTicket, changedBy, now, qaUserId);
                    if (createdTicket != null)
                    {
                        readyTickets.Add(createdTicket);
                    }
                }
            }
            return new QaReviewerChange(assignedDataUserIds, unassignedDataUserIds, unchangedCount, readyTickets, cancelledTickets);
        }

        public static void EnsureAssignableRole(string role)
        {
            if (role is not (RoleConstants.ROLE_DATA or RoleConstants.ROLE_QA))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"role phải là {RoleConstants.ROLE_DATA} hoặc {RoleConstants.ROLE_QA}");
            }
        }

        public static (string Box, string ProfileRange) ToNodeKey(string box, string profileRange)
        {
            return (ToMatchKey(box), ToMatchKey(profileRange));
        }

        // Chữ Việt dựng sẵn và tổ hợp là cùng một tên, như cây gộp theo collation DB; khác dấu vẫn là tên khác
        public static string ToMatchKey(string value)
        {
            return value.Trim().Normalize(NormalizationForm.FormC).ToUpperInvariant();
        }

        // Dòng (hộp, hồ sơ) thuộc item: cùng hộp, và item cả hộp hoặc cùng hồ sơ
        public static bool IsItemNode(string box, string? profileRange, AssignmentItem item)
        {
            return ToMatchKey(box) == ToMatchKey(item.Box)
                && (item.ProfileRange == null || (profileRange != null && ToMatchKey(profileRange) == ToMatchKey(item.ProfileRange)));
        }

        public static int CompareNatural(string? left, string? right)
        {
            left ??= String.Empty;
            right ??= String.Empty;
            var leftIndex = 0;
            var rightIndex = 0;
            while (leftIndex < left.Length && rightIndex < right.Length)
            {
                if (char.IsDigit(left[leftIndex]) && char.IsDigit(right[rightIndex]))
                {
                    var leftStart = leftIndex;
                    var rightStart = rightIndex;
                    while (leftIndex < left.Length && char.IsDigit(left[leftIndex]))
                    {
                        leftIndex++;
                    }
                    while (rightIndex < right.Length && char.IsDigit(right[rightIndex]))
                    {
                        rightIndex++;
                    }
                    var leftNumber = left[leftStart..leftIndex].TrimStart('0');
                    var rightNumber = right[rightStart..rightIndex].TrimStart('0');
                    var numberResult = leftNumber.Length != rightNumber.Length
                        ? leftNumber.Length.CompareTo(rightNumber.Length)
                        : string.CompareOrdinal(leftNumber, rightNumber);
                    if (numberResult != 0)
                    {
                        return numberResult;
                    }
                    continue;
                }

                var charResult = char.ToUpperInvariant(left[leftIndex]).CompareTo(char.ToUpperInvariant(right[rightIndex]));
                if (charResult != 0)
                {
                    return charResult;
                }
                leftIndex++;
                rightIndex++;
            }
            return (left.Length - leftIndex).CompareTo(right.Length - rightIndex);
        }

        public static List<AssignmentItem> NormalizeItems(List<AssignmentItem> items)
        {
            var wholeBoxKeys = items
                .Where(item => item.ProfileRange == null)
                .Select(item => ToMatchKey(item.Box))
                .ToHashSet();
            HashSet<(string, string?)> seenKeys = [];
            List<AssignmentItem> normalizedItems = [];
            foreach (var item in items)
            {
                var box = item.Box.Trim();
                var profileRange = item.ProfileRange?.Trim();
                if (profileRange != null && wholeBoxKeys.Contains(ToMatchKey(box)))
                {
                    continue;
                }
                if (seenKeys.Add((ToMatchKey(box), profileRange == null ? null : ToMatchKey(profileRange))))
                {
                    normalizedItems.Add(new AssignmentItem(box, profileRange));
                }
            }
            if (normalizedItems.Count > AssignmentConst.ITEMS_PER_REQUEST_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mỗi lần giao tối đa {AssignmentConst.ITEMS_PER_REQUEST_MAX} hộp / hồ sơ");
            }
            return normalizedItems;
        }

        // Văn bản đã xong phần nhập liệu: dự án có QA là QA đạt, dự án không QA là đã kiểm
        public static bool IsDataDone(int statusCheck, int statusQa, bool isQaEnabled)
        {
            return isQaEnabled ? statusQa == SubmissionConst.QA_PASSED : statusCheck == SubmissionConst.CHECKED;
        }

        public static AssignmentPlan BuildDataPlan(string assigneeUserId, List<AssignmentNode> nodes, List<AssignmentItem> emptyItems,
            List<AssignmentSubmissionRow> rows, HashSet<int> returnedToSameIds, bool isQaEnabled)
        {
            var freeRows = rows.Where(row => row.DataHolderUserId == null).ToList();
            // Văn bản đã xong chưa ai giữ không giao: người nhận không sửa được (826) và phiếu không còn lượt kiểm / chấm nào để chốt Xong
            var newRows = freeRows.Where(row => !IsDataDone(row.StatusCheck, row.StatusQa, isQaEnabled)).ToList();
            var otherHeldRows = rows.Where(row => row.DataHolderUserId != null && row.DataHolderUserId != assigneeUserId).ToList();
            // Người khác giữ mà đã kiểm / đang bị trả là phần Thu hồi để lại: ở lại người giữ, không chặn; chỉ văn bản chưa kiểm mới là xung đột
            var conflictRows = otherHeldRows.Where(row => row.StatusCheck == SubmissionConst.NOT_CHECKED).ToList();
            return new AssignmentPlan
            {
                Role = RoleConstants.ROLE_DATA,
                AssigneeUserId = assigneeUserId,
                Nodes = nodes,
                EmptyItems = emptyItems,
                TotalDocuments = rows.Count,
                NewSubmissionIds = newRows.Select(row => row.SubmissionId).ToList(),
                DoneDocuments = freeRows.Count - newRows.Count,
                AlreadyHeldDocuments = rows.Count(row => row.DataHolderUserId == assigneeUserId),
                ConflictDocuments = conflictRows.Count,
                KeptByHolderDocuments = otherHeldRows.Count - conflictRows.Count,
                ReturnedToSameDocuments = newRows.Count(row => returnedToSameIds.Contains(row.SubmissionId)),
                Conflicts = conflictRows
                    .GroupBy(row => (ToNodeKey(row.Box, row.ProfileRange), row.DataHolderUserId!))
                    .Select(group => new AssignmentConflict(group.First().Box, group.First().ProfileRange, group.Key.Item2, group.Count(), false))
                    .ToList(),
            };
        }

        public static AssignmentPlan BuildQaPlan(string assigneeUserId, List<AssignmentNode> nodes, List<AssignmentItem> emptyItems,
            List<AssignmentSubmissionRow> rows, List<QaOwnership> ownerships, HashSet<int> sameAsEntryIds)
        {
            var ownerByNode = ownerships
                .GroupBy(ownership => ToNodeKey(ownership.Box, ownership.ProfileRange))
                .ToDictionary(group => group.Key, group => group.First());
            var rowsByNode = rows.ToLookup(row => ToNodeKey(row.Box, row.ProfileRange));

            List<AssignmentConflict> conflicts = [];
            List<AssignmentNode> newOwnedNodes = [];
            foreach (var node in nodes)
            {
                var nodeKey = ToNodeKey(node.Box, node.ProfileRange);
                if (!ownerByNode.TryGetValue(nodeKey, out var owner))
                {
                    newOwnedNodes.Add(node);
                }
                else if (owner.QaUserId != assigneeUserId)
                {
                    conflicts.Add(new AssignmentConflict(node.Box, node.ProfileRange, owner.QaUserId, rowsByNode[nodeKey].Count(), true));
                }
            }

            var conflictRows = rows
                .Where(row => row.QaHolderUserId != null && row.QaHolderUserId != assigneeUserId && row.StatusQa != SubmissionConst.QA_PASSED)
                .ToList();
            conflicts.AddRange(conflictRows
                .GroupBy(row => (ToNodeKey(row.Box, row.ProfileRange), row.QaHolderUserId!))
                .Select(group => new AssignmentConflict(group.First().Box, group.First().ProfileRange, group.Key.Item2, group.Count(), false)));

            var freeRows = rows.Where(row => row.QaHolderUserId == null).ToList();
            return new AssignmentPlan
            {
                Role = RoleConstants.ROLE_QA,
                AssigneeUserId = assigneeUserId,
                Nodes = nodes,
                EmptyItems = emptyItems,
                TotalDocuments = rows.Count,
                NewSubmissionIds = freeRows
                    .Where(row => row.StatusCheck == SubmissionConst.CHECKED && row.StatusQa == SubmissionConst.QA_NOT_REVIEWED)
                    .Select(row => row.SubmissionId)
                    .ToList(),
                AlreadyHeldDocuments = rows.Count(row => row.QaHolderUserId == assigneeUserId),
                ConflictDocuments = conflictRows.Count,
                LaterDocuments = freeRows.Count(row => row.StatusCheck != SubmissionConst.CHECKED),
                SameAsEntryDocuments = rows.Count(row => sameAsEntryIds.Contains(row.SubmissionId)),
                Conflicts = conflicts,
                NewOwnedNodes = newOwnedNodes,
                OwnershipTicketId = ownerships.FirstOrDefault(ownership => ownership.QaUserId == assigneeUserId)?.TicketId,
            };
        }

        public static List<UserFriendlyException> ResolveBlockErrors(AssignmentPlan plan)
        {
            List<UserFriendlyException> errors = [];
            if (plan.EmptyItems.Count > 0)
            {
                errors.Add(new UserFriendlyException(ErrorCodes.OperationErrorAssignmentNodeEmpty,
                    $"Hộp / hồ sơ không có văn bản để giao: {string.Join(", ", plan.EmptyItems.Select(item => item.ProfileRange == null ? item.Box : $"{item.Box} / {item.ProfileRange}"))}"));
            }
            if (plan.Conflicts.Count > 0)
            {
                errors.Add(new UserFriendlyException(ErrorCodes.OperationErrorAssignmentConflict));
            }
            if (plan.SameAsEntryDocuments > 0)
            {
                errors.Add(new UserFriendlyException(ErrorCodes.ConstructionErrorQaSameAsEntry));
            }

            var isNothingToAssign = plan.Role == RoleConstants.ROLE_DATA
                ? plan.NewSubmissionIds.Count == 0
                : plan.NewSubmissionIds.Count == 0 && (plan.LaterDocuments == 0 || plan.NewOwnedNodes.Count == 0);
            if (isNothingToAssign)
            {
                errors.Add(new UserFriendlyException(ErrorCodes.OperationErrorNothingToAssign));
            }
            if (plan.Role == RoleConstants.ROLE_DATA && plan.NewSubmissionIds.Count > AssignmentConst.DATA_TICKET_MAX_DOCUMENTS)
            {
                errors.Add(new UserFriendlyException(ErrorCodes.OperationErrorTicketTooLarge));
            }
            if (plan.Role == RoleConstants.ROLE_QA && plan.NewSubmissionIds.Count > QaAssignmentConst.TICKET_MAX_DOCUMENTS)
            {
                errors.Add(new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketTooLarge));
            }
            return errors;
        }

        public static void EnsurePlanSavable(AssignmentPlan plan)
        {
            var firstError = ResolveBlockErrors(plan).FirstOrDefault();
            if (firstError != null)
            {
                throw firstError;
            }
        }

        public async Task<AssignmentPlan> PlanAsync(OperationAccess access, string role, string assigneeUserId, List<AssignmentItem> items)
        {
            EnsureAssignableRole(role);
            ProjectMemberDomainService.EnsureRoleEnabled(access.Project, role);
            var projectId = access.Project.Id;
            var documentTypeId = access.DocumentType.Id;
            if (role == RoleConstants.ROLE_QA)
            {
                await EnsureNotQaSamplingAsync(projectId);
            }
            await EnsureAssigneeAsync(access, assigneeUserId, role);

            var normalizedItems = NormalizeItems(items);
            var boxes = normalizedItems.Select(item => item.Box).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var boxRows = await _assignmentRepository.GetSubmissionRowsAsync(projectId, documentTypeId, boxes);

            List<AssignmentNode> nodes = [];
            List<AssignmentItem> emptyItems = [];
            HashSet<(string, string)> nodeKeys = [];
            foreach (var item in normalizedItems)
            {
                var itemRows = boxRows
                    .Where(row => IsItemNode(row.Box, row.ProfileRange, item))
                    .ToList();
                if (itemRows.Count == 0)
                {
                    emptyItems.Add(item);
                    continue;
                }
                nodes.AddRange(itemRows
                    .Where(row => nodeKeys.Add(ToNodeKey(row.Box, row.ProfileRange)))
                    .Select(row => new AssignmentNode(row.Box, row.ProfileRange)));
            }
            var rows = boxRows.Where(row => nodeKeys.Contains(ToNodeKey(row.Box, row.ProfileRange))).ToList();

            if (role == RoleConstants.ROLE_DATA)
            {
                var returnedFreeIds = rows
                    .Where(row => row.DataHolderUserId == null && row.StatusCheck == SubmissionConst.RETURNED)
                    .Select(row => row.SubmissionId)
                    .ToList();
                var returnedToSameIds = await _assignmentRepository.GetSubmissionIdsCheckedByAsync(returnedFreeIds, assigneeUserId);
                return BuildDataPlan(assigneeUserId, nodes, emptyItems, rows, returnedToSameIds, access.Project.IsQaEnabled);
            }

            var sameAsEntryIds = await _assignmentRepository.GetSubmissionIdsCheckedByAsync(rows.Select(row => row.SubmissionId).ToList(), assigneeUserId);
            sameAsEntryIds.UnionWith(rows.Where(row => row.DataHolderUserId == assigneeUserId).Select(row => row.SubmissionId));
            var ownerships = await _assignmentRepository.GetActiveQaOwnershipsAsync(projectId, documentTypeId);
            return BuildQaPlan(assigneeUserId, nodes, emptyItems, rows, ownerships, sameAsEntryIds);
        }

        // Văn bản chưa giao của cặp theo thứ tự Hộp, Hồ sơ, Id; Data lấy văn bản chưa có người giữ (gồm văn bản về pool) trừ văn bản đã xong,
        // QA lấy văn bản Đã kiểm + Chưa QA chưa có người giữ và không nằm trong nút đã có người phụ trách QA
        public async Task<BulkAssignmentPool> FindBulkPoolAsync(OperationAccess access, string role)
        {
            EnsureAssignableRole(role);
            ProjectMemberDomainService.EnsureRoleEnabled(access.Project, role);
            var pairRows = await _assignmentRepository.GetSubmissionRowsAsync(access.Project.Id, access.DocumentType.Id, null);

            List<AssignmentSubmissionRow> candidateRows;
            var doneDocuments = 0;
            if (role == RoleConstants.ROLE_DATA)
            {
                var freeRows = pairRows.Where(row => row.DataHolderUserId == null).ToList();
                candidateRows = freeRows.Where(row => !IsDataDone(row.StatusCheck, row.StatusQa, access.Project.IsQaEnabled)).ToList();
                doneDocuments = freeRows.Count - candidateRows.Count;
            }
            else
            {
                var ownedNodeKeys = (await _assignmentRepository.GetActiveQaOwnershipsAsync(access.Project.Id, access.DocumentType.Id))
                    .Select(ownership => ToNodeKey(ownership.Box, ownership.ProfileRange))
                    .ToHashSet();
                candidateRows = pairRows
                    .Where(row => row.QaHolderUserId == null && row.StatusCheck == SubmissionConst.CHECKED && row.StatusQa == SubmissionConst.QA_NOT_REVIEWED
                        && !ownedNodeKeys.Contains(ToNodeKey(row.Box, row.ProfileRange)))
                    .ToList();
            }
            candidateRows.Sort((left, right) =>
            {
                var result = CompareNatural(left.Box, right.Box);
                if (result == 0)
                {
                    result = CompareNatural(left.ProfileRange, right.ProfileRange);
                }
                return result != 0 ? result : left.SubmissionId.CompareTo(right.SubmissionId);
            });

            return new BulkAssignmentPool
            {
                Role = role,
                CandidateRows = candidateRows,
                CanUseBox = pairRows.Any(row => row.Box.Trim().Length > 0),
                CanUseProfile = pairRows.Any(row => row.ProfileRange.Trim().Length > 0),
                AvailableBoxes = candidateRows.Where(row => row.Box.Trim().Length > 0).Select(row => ToMatchKey(row.Box)).Distinct().Count(),
                AvailableProfiles = candidateRows.Where(row => row.ProfileRange.Trim().Length > 0).Select(row => ToNodeKey(row.Box, row.ProfileRange)).Distinct().Count(),
                InPoolDocuments = role == RoleConstants.ROLE_DATA ? candidateRows.Count(row => row.StatusCheck == SubmissionConst.RETURNED) : 0,
                DoneDocuments = doneDocuments,
            };
        }

        public async Task<BulkAssignmentPlan> PlanBulkAsync(OperationAccess access, string role, string unit, string mode, List<BulkAssignee> assignees)
        {
            if (!AssignmentConst.BULK_UNITS.Contains(unit))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"unit phải là {string.Join(" / ", AssignmentConst.BULK_UNITS)}");
            }
            if (!AssignmentConst.BULK_MODES.Contains(mode))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"mode phải là {string.Join(" / ", AssignmentConst.BULK_MODES)}");
            }
            if (assignees.Count is 0 or > AssignmentConst.BULK_ASSIGNEES_MAX)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, $"Mỗi lượt chia cho 1 đến {AssignmentConst.BULK_ASSIGNEES_MAX} người");
            }
            if (assignees.Select(assignee => assignee.UserId).Distinct().Count() != assignees.Count)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Danh sách người nhận bị trùng");
            }

            if (role == RoleConstants.ROLE_QA)
            {
                await EnsureNotQaSamplingAsync(access.Project.Id);
            }
            var pool = await FindBulkPoolAsync(access, role);
            if ((unit == AssignmentConst.BULK_UNIT_BOX && !pool.CanUseBox) || (unit == AssignmentConst.BULK_UNIT_PROFILE && !pool.CanUseProfile))
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Cặp dự án · loại văn bản không có hộp / hồ sơ để chia theo đơn vị này");
            }
            foreach (var assignee in assignees)
            {
                await EnsureAssigneeAsync(access, assignee.UserId, role);
            }

            HashSet<(int SubmissionId, string UserId)> sameAsEntryKeys = [];
            if (role == RoleConstants.ROLE_QA)
            {
                sameAsEntryKeys = await _assignmentRepository.GetSubmissionCheckersAsync(
                    pool.CandidateRows.Select(row => row.SubmissionId).ToList(), assignees.Select(assignee => assignee.UserId).ToList());
                sameAsEntryKeys.UnionWith(pool.CandidateRows
                    .Where(row => row.DataHolderUserId != null)
                    .Select(row => (row.SubmissionId, row.DataHolderUserId!)));
            }

            Dictionary<string, AssigneeSpeed>? speeds = null;
            HashSet<(int SubmissionId, string UserId)> previousHolderKeys = [];
            if (mode == AssignmentConst.BULK_MODE_BY_PROGRESS)
            {
                if (role != RoleConstants.ROLE_DATA)
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest, AssignmentConst.BY_PROGRESS_DATA_ONLY_MESSAGE);
                }
                var userIds = assignees.Select(assignee => assignee.UserId).ToList();
                // Đầu vào chốt theo ngày (năng suất tới hết hôm qua, tồn lúc 0 giờ) để lúc lưu tính lại ra đúng phương án đã xem trước
                var dayStart = DateTimeUtils.GetVietnamTime().Date;
                var days = _assignmentRepository.GetProductivityDays(userIds, dayStart.AddDays(-AssignmentConst.PRODUCTIVITY_WINDOW_DAYS), dayStart);
                var backlogs = _assignmentRepository.GetDataBacklogs(userIds, dayStart);
                speeds = ResolveSpeeds(userIds, dayStart, days, backlogs);
                previousHolderKeys = await _assignmentRepository.GetSubmissionCheckersAsync(
                    pool.CandidateRows.Where(row => row.StatusCheck == SubmissionConst.RETURNED).Select(row => row.SubmissionId).ToList(), userIds);
            }
            return BuildBulkPlan(pool, unit, mode, assignees, sameAsEntryKeys, speeds, previousHolderKeys);
        }

        // Năng suất (văn bản / ngày, mọi dự án) và tồn (ngày) của từng người nhận; chưa đủ dữ liệu thì dùng trung vị của nhóm được chia,
        // cả nhóm chưa có thì coi mọi người bằng nhau
        public static Dictionary<string, AssigneeSpeed> ResolveSpeeds(List<string> userIds, DateTime dayStart,
            List<ProductivityDayRow> days, List<DataBacklogRow> backlogs)
        {
            // Nhập liệu làm mọi ngày: ngày không có lượt kiểm là 0, chuỗi tính từ ngày đầu có ghi nhận tới hết hôm qua
            double? OwnSpeed(string userId)
            {
                var perDay = days.Where(day => day.UserId == userId).ToDictionary(day => day.Day.Date, day => day.Documents);
                if (perDay.Count == 0)
                {
                    return null;
                }
                var firstDay = perDay.Keys.Min();
                if ((dayStart - firstDay).Days < AssignmentConst.PRODUCTIVITY_MIN_DAYS)
                {
                    return null;
                }
                double speed = perDay[firstDay];
                for (var day = firstDay.AddDays(1); day < dayStart; day = day.AddDays(1))
                {
                    speed = AssignmentConst.PRODUCTIVITY_EWMA_ALPHA * perDay.GetValueOrDefault(day) + (1 - AssignmentConst.PRODUCTIVITY_EWMA_ALPHA) * speed;
                }
                return speed;
            }

            var ownSpeeds = userIds.ToDictionary(userId => userId, OwnSpeed);
            var knownSpeeds = ownSpeeds.Values.Where(speed => speed != null).Select(speed => speed!.Value).Order().ToList();
            double? median = knownSpeeds.Count == 0
                ? null
                : knownSpeeds.Count % 2 == 1
                    ? knownSpeeds[knownSpeeds.Count / 2]
                    : (knownSpeeds[knownSpeeds.Count / 2 - 1] + knownSpeeds[knownSpeeds.Count / 2]) / 2;
            var backlogByUser = backlogs.ToDictionary(backlog => backlog.UserId, backlog => backlog.Documents);

            return userIds.ToDictionary(userId => userId, userId =>
            {
                var ownSpeed = ownSpeeds[userId];
                // Cả nhóm chưa ai có năng suất thì mọi người bằng nhau, chỉ để so sánh, màn hình không hiện số này
                var (speed, source) = ownSpeed != null
                    ? (ownSpeed.Value, AssignmentConst.SPEED_SOURCE_SELF)
                    : median != null
                        ? (median.Value, AssignmentConst.SPEED_SOURCE_GROUP_MEDIAN)
                        : (AssignmentConst.PRODUCTIVITY_UNKNOWN_DOCUMENTS_PER_DAY, AssignmentConst.SPEED_SOURCE_NONE);
                return new AssigneeSpeed(userId, speed, source, backlogByUser.GetValueOrDefault(userId) / speed);
            });
        }

        public static BulkAssignmentPlan BuildBulkPlan(BulkAssignmentPool pool, string unit, string mode, List<BulkAssignee> assignees,
            HashSet<(int SubmissionId, string UserId)> sameAsEntryKeys, Dictionary<string, AssigneeSpeed>? speeds = null,
            HashSet<(int SubmissionId, string UserId)>? previousHolderKeys = null)
        {
            var rows = pool.CandidateRows;
            var personCount = assignees.Count;
            var cap = pool.Role == RoleConstants.ROLE_DATA ? AssignmentConst.DATA_TICKET_MAX_DOCUMENTS : QaAssignmentConst.TICKET_MAX_DOCUMENTS;

            // Đơn vị là danh sách vị trí văn bản; văn bản không có hộp gom thành một nhóm riêng ở cả BOX và PROFILE
            List<List<int>> units = [];
            Dictionary<(string, string), List<int>> unitByKey = [];
            for (var index = 0; index < rows.Count; index++)
            {
                if (unit == AssignmentConst.BULK_UNIT_DOCUMENT)
                {
                    units.Add([index]);
                    continue;
                }
                var (boxKey, profileKey) = ToNodeKey(rows[index].Box, rows[index].ProfileRange);
                var unitKey = unit == AssignmentConst.BULK_UNIT_BOX || boxKey.Length == 0 ? (boxKey, String.Empty) : (boxKey, profileKey);
                if (!unitByKey.TryGetValue(unitKey, out var unitPositions))
                {
                    unitPositions = [];
                    unitByKey[unitKey] = unitPositions;
                    units.Add(unitPositions);
                }
                unitPositions.Add(index);
            }

            var unitOwners = Enumerable.Repeat(-1, units.Count).ToArray();
            switch (mode)
            {
                case AssignmentConst.BULK_MODE_EVEN:
                {
                    // Mốc cộng dồn của người thứ i là phần chia đều (người đầu nhận phần dư); lấy thêm đơn vị khi tổng sau khi lấy
                    // gần mốc hơn tổng trước khi lấy, người cuối nhận hết phần còn lại
                    var unitIndex = 0;
                    var assignedDocuments = 0;
                    var target = 0;
                    for (var person = 0; person < personCount; person++)
                    {
                        target += rows.Count / personCount + (person < rows.Count % personCount ? 1 : 0);
                        while (unitIndex < units.Count)
                        {
                            var nextTotal = assignedDocuments + units[unitIndex].Count;
                            if (person < personCount - 1 && Math.Abs(nextTotal - target) > Math.Abs(assignedDocuments - target))
                            {
                                break;
                            }
                            unitOwners[unitIndex++] = person;
                            assignedDocuments = nextTotal;
                        }
                    }
                    break;
                }
                case AssignmentConst.BULK_MODE_SEQUENTIAL:
                {
                    // Đơn vị không vừa phần trần còn lại thì sang người sau; đơn vị một mình đã vượt trần vẫn giao để báo vượt trần
                    var person = 0;
                    var personDocuments = 0;
                    for (var unitIndex = 0; unitIndex < units.Count; unitIndex++)
                    {
                        while (person < personCount && personDocuments > 0 && personDocuments + units[unitIndex].Count > cap)
                        {
                            person++;
                            personDocuments = 0;
                        }
                        if (person == personCount)
                        {
                            break;
                        }
                        unitOwners[unitIndex] = person;
                        personDocuments += units[unitIndex].Count;
                    }
                    break;
                }
                case AssignmentConst.BULK_MODE_ROUND_ROBIN:
                    for (var unitIndex = 0; unitIndex < units.Count; unitIndex++)
                    {
                        unitOwners[unitIndex] = unitIndex % personCount;
                    }
                    break;
                case AssignmentConst.BULK_MODE_BY_PROGRESS:
                {
                    var loads = new int[personCount];
                    var boxesByPerson = Enumerable.Range(0, personCount).Select(_ => new HashSet<string>()).ToList();
                    HashSet<(int SubmissionId, string UserId)> previousKeys = previousHolderKeys ?? [];
                    double Finish(int person, int documents)
                    {
                        var speed = speeds![assignees[person].UserId];
                        return speed.BacklogDays + (loads[person] + documents) / speed.DocumentsPerDay;
                    }

                    // LPT theo năng suất: đơn vị lớn trước (OrderByDescending ổn định nên bằng nhau giữ thứ tự Hộp → Hồ sơ của pool),
                    // giao người xong sớm nhất còn dưới trần
                    foreach (var unitIndex in Enumerable.Range(0, units.Count).OrderByDescending(index => units[index].Count).ToList())
                    {
                        var documents = units[unitIndex].Count;
                        var candidates = Enumerable.Range(0, personCount).Where(person => loads[person] + documents <= cap).ToList();
                        if (candidates.Count == 0)
                        {
                            // Như Tuần tự: đơn vị một mình đã vượt trần vẫn giao người chưa nhận gì để báo vượt trần; còn lại là hết chỗ, để chưa giao
                            if (documents <= cap)
                            {
                                continue;
                            }
                            candidates = Enumerable.Range(0, personCount).Where(person => loads[person] == 0).ToList();
                            if (candidates.Count == 0)
                            {
                                continue;
                            }
                        }

                        // Văn bản về pool tránh người từng kiểm nó, chỉ giao lại họ khi không còn ai
                        var notPrevious = candidates
                            .Where(person => !units[unitIndex].Any(position => previousKeys.Contains((rows[position].SubmissionId, assignees[person].UserId))))
                            .ToList();
                        if (notPrevious.Count > 0)
                        {
                            candidates = notPrevious;
                        }

                        // Xong gần bằng nhau thì ưu tiên người đã nhận cùng hộp, để ít phải chuyền hộp giấy giữa hai người;
                        // MinBy lấy phần tử đầu khi bằng nhau nên kết quả tất định theo thứ tự danh sách gửi lên
                        var boxKey = ToMatchKey(rows[units[unitIndex][0]].Box);
                        var earliest = candidates.Min(person => Finish(person, documents));
                        var near = candidates
                            .Where(person => Finish(person, documents) - earliest <= AssignmentConst.BY_PROGRESS_SAME_BOX_EPSILON_DAYS)
                            .ToList();
                        var sameBox = boxKey.Length == 0 ? new List<int>() : near.Where(person => boxesByPerson[person].Contains(boxKey)).ToList();
                        var chosen = (sameBox.Count > 0 ? sameBox : near).MinBy(person => Finish(person, documents));
                        unitOwners[unitIndex] = chosen;
                        loads[chosen] += documents;
                        boxesByPerson[chosen].Add(boxKey);
                    }
                    break;
                }
                default:
                {
                    if (assignees.Any(assignee => assignee.Quantity is null or < 0))
                    {
                        throw new UserFriendlyException(ErrorCodes.BadRequest, "Chia nhập tay phải nhập số đơn vị (từ 0) cho từng người");
                    }
                    var totalQuantity = assignees.Sum(assignee => assignee.Quantity!.Value);
                    if (totalQuantity > units.Count)
                    {
                        throw new UserFriendlyException(ErrorCodes.BadRequest, $"Tổng số đơn vị ({totalQuantity}) vượt số đơn vị có thể chia ({units.Count})");
                    }
                    var unitIndex = 0;
                    for (var person = 0; person < personCount; person++)
                    {
                        for (var count = 0; count < assignees[person].Quantity!.Value; count++)
                        {
                            unitOwners[unitIndex++] = person;
                        }
                    }
                    break;
                }
            }

            var documentOwners = new int[rows.Count];
            for (var unitIndex = 0; unitIndex < units.Count; unitIndex++)
            {
                foreach (var position in units[unitIndex])
                {
                    documentOwners[position] = unitOwners[unitIndex];
                }
            }

            // QA không chấm văn bản mình đang giữ Data hoặc từng kiểm: văn bản đó sang người kế tiếp đủ điều kiện, không ai nhận thì để chưa giao
            var skippedSameAsEntry = 0;
            if (pool.Role == RoleConstants.ROLE_QA)
            {
                for (var position = 0; position < rows.Count; position++)
                {
                    var owner = documentOwners[position];
                    var submissionId = rows[position].SubmissionId;
                    if (owner < 0 || !sameAsEntryKeys.Contains((submissionId, assignees[owner].UserId)))
                    {
                        continue;
                    }
                    documentOwners[position] = Enumerable.Range(1, personCount - 1)
                        .Select(offset => (owner + offset) % personCount)
                        .Where(candidate => !sameAsEntryKeys.Contains((submissionId, assignees[candidate].UserId)))
                        .DefaultIfEmpty(-1)
                        .First();
                    if (documentOwners[position] < 0)
                    {
                        skippedSameAsEntry++;
                    }
                }
            }

            var positionsByPerson = Enumerable.Range(0, personCount).Select(_ => new List<int>()).ToList();
            for (var position = 0; position < rows.Count; position++)
            {
                if (documentOwners[position] >= 0)
                {
                    positionsByPerson[documentOwners[position]].Add(position);
                }
            }
            string FormatNode(AssignmentSubmissionRow row) => row.Box.Trim().Length == 0
                ? AssignmentConst.BULK_NO_BOX_LABEL
                : row.ProfileRange.Trim().Length == 0 ? row.Box.Trim() : string.Format(AssignmentConst.BULK_NODE_LABEL_FORMAT, row.Box.Trim(), row.ProfileRange.Trim());

            var persons = assignees
                .Select((assignee, person) =>
                {
                    var positions = positionsByPerson[person];
                    var personRows = positions.Select(position => rows[position]).ToList();
                    return new BulkAssignmentPerson
                    {
                        UserId = assignee.UserId,
                        Rows = personRows,
                        Units = unitOwners.Count(owner => owner == person),
                        OverLimit = pool.Role == RoleConstants.ROLE_DATA && personRows.Count > AssignmentConst.DATA_TICKET_MAX_DOCUMENTS,
                        RangeLabel = positions.Count == 0
                            ? null
                            : unit == AssignmentConst.BULK_UNIT_DOCUMENT
                                ? string.Format(AssignmentConst.BULK_RANGE_DOCUMENT_FORMAT, positions[0] + 1, positions[^1] + 1)
                                : string.Format(AssignmentConst.BULK_RANGE_NODE_FORMAT, FormatNode(personRows[0]), FormatNode(personRows[^1])),
                        Speed = speeds?.GetValueOrDefault(assignee.UserId),
                    };
                })
                .ToList();

            // Mã xem trước băm danh sách người → văn bản; lúc giao tính lại khác mã là dữ liệu đã đổi
            var tokenSource = string.Join(";", persons.Select(person =>
                $"{person.UserId}:{string.Join(",", person.Rows.Select(row => row.SubmissionId).Order())}"));
            return new BulkAssignmentPlan
            {
                Pool = pool,
                Persons = persons,
                UnassignedDocuments = documentOwners.Count(owner => owner < 0),
                SkippedSameAsEntry = skippedSameAsEntry,
                PreviewToken = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tokenSource))),
            };
        }

        public static List<UserFriendlyException> ResolveBulkBlockErrors(BulkAssignmentPlan plan)
        {
            List<UserFriendlyException> errors = [];
            if (plan.Persons.All(person => person.Rows.Count == 0))
            {
                errors.Add(new UserFriendlyException(ErrorCodes.OperationErrorNothingToAssign));
            }
            if (plan.Persons.Any(person => person.OverLimit))
            {
                errors.Add(new UserFriendlyException(ErrorCodes.OperationErrorTicketTooLarge));
            }
            return errors;
        }

        public async Task<string?> ResolveRestrictedUserIdAsync(int projectId, int documentTypeId, string userId)
        {
            if (PermissionDomainService.IsAdmin(await _roleRepository.GetRoleNamesByUserIdAsync(userId)))
            {
                return null;
            }
            // Dự án Lưu trữ chỉ Admin thấy: người khác nhận 303 như dự án không tồn tại
            if ((await _projectMemberRepository.FindProjectAsync(projectId))?.Status == ProjectConst.ARCHIVED)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorProjectNotFound);
            }
            if ((await _roleRepository.GetPermissionKeysByUserIdAsync(userId)).Contains(PermissionConstants.FUNCTION_ASSIGNMENT_VIEW_ALL_SUBMISSION)
                && await _projectMemberRepository.FindActiveLeaderAsync(projectId, documentTypeId, userId) != null)
            {
                return null;
            }
            if (!await _assignmentRepository.IsMemberAsync(projectId, documentTypeId, userId))
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorSubmissionNotAssigned);
            }
            return userId;
        }

        public async Task EnsureCanViewAsync(Submission submission, string userId)
        {
            if (await ResolveRestrictedUserIdAsync(submission.ProjectId, submission.DocumentTypeId, userId) == null)
            {
                return;
            }
            var dataHolder = await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_DATA);
            var qaHolder = await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_QA);
            if (dataHolder?.UserId != userId && qaHolder?.UserId != userId)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorSubmissionNotAssigned);
            }
        }

        public async Task EnsureCanCheckAsync(Submission submission, string userId)
        {
            if (await ResolveRestrictedUserIdAsync(submission.ProjectId, submission.DocumentTypeId, userId) == null)
            {
                return;
            }
            var dataHolder = await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_DATA);
            if (dataHolder?.UserId != userId)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorSubmissionNotAssigned);
            }
            if (submission.StatusQa == SubmissionConst.QA_PASSED)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorSubmissionQaPassedLocked);
            }
        }

        // Thứ tự khoá chung là cặp rồi mới văn bản rồi mới dự án (như Xoá / import / giao việc). Mọi dự án kể cả không QA đều khoá cặp,
        // để Check xếp hàng với import (không bị import ghi đè ô vừa lưu) và không khoá ngược chiều import gây deadlock
        public Task LockPairBeforeSubmissionAsync(Project project, int documentTypeId)
        {
            return _assignmentRepository.LockPairAsync(project.Id, documentTypeId);
        }

        public async Task<QaOwnership?> ResolveQaOwnerForCheckedAsync(Submission submission)
        {
            if (submission.StatusQa != SubmissionConst.QA_NOT_REVIEWED
                || await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_QA) != null)
            {
                return null;
            }
            var nodeKey = ToNodeKey(submission.Box, submission.ProfileRange);
            var owner = (await _assignmentRepository.GetActiveQaOwnershipsAsync(submission.ProjectId, submission.DocumentTypeId))
                .FirstOrDefault(ownership => ToNodeKey(ownership.Box, ownership.ProfileRange) == nodeKey);
            if (owner == null
                || await _assignmentRepository.FindActiveMemberAsync(submission.ProjectId, submission.DocumentTypeId, owner.QaUserId, RoleConstants.ROLE_QA) == null)
            {
                return null;
            }
            var dataHolder = await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_DATA);
            if (dataHolder?.UserId == owner.QaUserId
                || (await _assignmentRepository.GetSubmissionIdsCheckedByAsync([submission.Id], owner.QaUserId)).Count > 0)
            {
                return null;
            }

            await _assignmentRepository.LockPairAsync(submission.ProjectId, submission.DocumentTypeId);
            return await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_QA) == null ? owner : null;
        }

        // Bản theo lô của ResolveQaOwnerForCheckedAsync cho văn bản cùng cặp đang Chờ QA (QA vừa bật lại): cùng luật, mỗi bước tra DB một lần cho cả lô thay vì từng văn bản.
        // Văn bản đang có người giữ QA, không có QA phụ trách hợp lệ, QA là người nhập / người đã kiểm, hoặc QA chấm mẫu thì không có trong kết quả
        public async Task<Dictionary<int, QaOwnership>> ResolveQaOwnersForCheckedAsync(List<Submission> submissions)
        {
            var projectId = submissions[0].ProjectId;
            var documentTypeId = submissions[0].DocumentTypeId;
            await _assignmentRepository.LockPairAsync(projectId, documentTypeId);

            var holders = await _assignmentRepository.GetHoldersAsync(submissions.Select(submission => submission.Id).ToList());
            var qaHeldSubmissionIds = holders.Where(holder => holder.Role == RoleConstants.ROLE_QA).Select(holder => holder.SubmissionId).ToHashSet();
            var dataHolderUserIdBySubmissionId = holders.Where(holder => holder.Role == RoleConstants.ROLE_DATA).ToDictionary(holder => holder.SubmissionId, holder => holder.UserId);

            var ownerByNodeKey = (await _assignmentRepository.GetActiveQaOwnershipsAsync(projectId, documentTypeId))
                .GroupBy(ownership => ToNodeKey(ownership.Box, ownership.ProfileRange))
                .ToDictionary(group => group.Key, group => group.First());
            HashSet<string> usableQaUserIds = [];
            foreach (var qaUserId in ownerByNodeKey.Values.Select(ownership => ownership.QaUserId).Distinct())
            {
                if (await _assignmentRepository.FindActiveMemberAsync(projectId, documentTypeId, qaUserId, RoleConstants.ROLE_QA) != null)
                {
                    usableQaUserIds.Add(qaUserId);
                }
            }

            Dictionary<int, QaOwnership> ownerBySubmissionId = [];
            var submissionsByOwner = submissions
                .Where(submission => !qaHeldSubmissionIds.Contains(submission.Id) && ownerByNodeKey.ContainsKey(ToNodeKey(submission.Box, submission.ProfileRange)))
                .GroupBy(submission => ownerByNodeKey[ToNodeKey(submission.Box, submission.ProfileRange)])
                .Where(group => usableQaUserIds.Contains(group.Key.QaUserId));
            foreach (var ownerGroup in submissionsByOwner)
            {
                var checkedByOwnerIds = await _assignmentRepository.GetSubmissionIdsCheckedByAsync(ownerGroup.Select(submission => submission.Id).ToList(), ownerGroup.Key.QaUserId);
                foreach (var submission in ownerGroup.Where(submission => !checkedByOwnerIds.Contains(submission.Id)
                    && dataHolderUserIdBySubmissionId.GetValueOrDefault(submission.Id) != ownerGroup.Key.QaUserId))
                {
                    ownerBySubmissionId[submission.Id] = ownerGroup.Key;
                }
            }
            return ownerBySubmissionId;
        }

        public async Task<QaResultOnEntry?> ApplyQaResultAsync(Submission submission, int newStatusQa, string? modifiedBy, DateTime now)
        {
            var dataHolder = await _assignmentRepository.FindHolderAsync(submission.Id, RoleConstants.ROLE_DATA);
            if (dataHolder == null)
            {
                return null;
            }
            if (newStatusQa != SubmissionConst.QA_FAILED)
            {
                return new QaResultOnEntry(await _assignmentRepository.FindTicketByIdAsync(dataHolder.TicketId)
                    ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound), dataHolder.UserId, null);
            }

            await _assignmentRepository.LockPairAsync(submission.ProjectId, submission.DocumentTypeId);
            var ticket = await _assignmentRepository.FindTicketByIdAsync(dataHolder.TicketId)
                ?? throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
            string? releaseReason = null;
            if (ticket.Status != AssignmentConst.STATUS_ACTIVE)
            {
                releaseReason = "bị trả khi phiếu đã DONE";
            }
            else if (!await _assignmentRepository.IsMemberAsync(submission.ProjectId, submission.DocumentTypeId, dataHolder.UserId))
            {
                releaseReason = "bị trả khi người nhập đã bị gỡ khỏi dự án";
                ticket.DecreaseDocuments(1, modifiedBy, now);
            }
            else if (dataHolder.IncreaseReturnAndShouldRelease(modifiedBy, now))
            {
                releaseReason = $"bị trả lần {dataHolder.ReturnCount}";
                ticket.DecreaseDocuments(1, modifiedBy, now);
            }
            if (releaseReason != null)
            {
                _assignmentRepository.DeleteHolder(dataHolder);
            }
            return new QaResultOnEntry(ticket, dataHolder.UserId, releaseReason);
        }

        public async Task<bool> TryMarkDoneAsync(AssignmentTicket ticket, bool isQaEnabled, DateTime doneAt)
        {
            if (ticket.Status == AssignmentConst.STATUS_ACTIVE && await _assignmentRepository.CountDataNotDoneAsync(ticket.Id, isQaEnabled) == 0)
            {
                return await _assignmentRepository.TryMarkDoneAsync(ticket.Id, doneAt) > 0;
            }
            return false;
        }

        public async Task<AssignmentChangePlan> PlanRevokeAsync(OperationAccess access, int? ticketId, string? holderUserId, List<AssignmentItem>? items)
        {
            var isByTicket = ticketId != null && holderUserId == null && (items == null || items.Count == 0);
            var isByNode = ticketId == null && holderUserId != null && items is { Count: > 0 };
            if (!isByTicket && !isByNode)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Gửi ticketId, hoặc assigneeUserId kèm hộp / hồ sơ");
            }
            var projectId = access.Project.Id;
            var documentTypeId = access.DocumentType.Id;

            // Theo phiếu: phạm vi = các nút của phiếu; theo nút: mọi phiếu Data ACTIVE của người đó trong cặp
            List<AssignmentTicket> tickets;
            List<AssignmentItem> scopeItems;
            if (isByTicket)
            {
                var ticket = await _assignmentRepository.FindTicketByIdAsync(ticketId!.Value);
                if (ticket == null || ticket.ProjectId != projectId || ticket.DocumentTypeId != documentTypeId || ticket.Role != RoleConstants.ROLE_DATA)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
                }
                ticket.EnsureActive();
                holderUserId = ticket.AssigneeUserId;
                tickets = [ticket];
                scopeItems = (await _assignmentRepository.GetTicketItemsAsync(ticket.Id))
                    .Select(item => new AssignmentItem(item.Box, item.ProfileRange ?? ""))
                    .ToList();
            }
            else
            {
                tickets = await _projectMemberRepository.GetActiveAssignmentTicketsAsync(projectId, documentTypeId, holderUserId!, RoleConstants.ROLE_DATA);
                if (tickets.Count == 0)
                {
                    throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotActive);
                }
                scopeItems = NormalizeItems(items!);
            }

            var ticketIds = tickets.Select(ticket => ticket.Id).ToHashSet();
            var scopedRows = (await _assignmentRepository.GetHolderRowsAsync(projectId, documentTypeId, RoleConstants.ROLE_DATA, holderUserId!, scopeItems))
                .Where(row => ticketIds.Contains(row.TicketId))
                .ToList();
            // Phiếu đang chấm mẫu đã kiểm hết nên không còn văn bản chưa kiểm: chặn 362 trước khi báo không có gì để thu hồi
            await EnsureSampleTicketsUnlockedAsync(scopedRows.Select(row => row.TicketId).Distinct().ToList());
            var rows = scopedRows.Where(row => row.StatusCheck == SubmissionConst.NOT_CHECKED).ToList();
            if (rows.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorNothingToRevoke);
            }
            var affectedTicketIds = rows.Select(row => row.TicketId).ToHashSet();
            return new AssignmentChangePlan(holderUserId!, tickets.Where(ticket => affectedTicketIds.Contains(ticket.Id)).ToList(), rows);
        }

        public async Task<AssignmentChangePlan> PlanTransferAsync(OperationAccess access, string fromUserId, string toUserId, int? ticketId, List<AssignmentItem>? items)
        {
            if (fromUserId == toUserId)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Người nhận phải khác người chuyển");
            }
            // Phía người chuyển dùng chung luật thu hồi; chuyển theo phiếu thì phiếu phải của đúng người chuyển
            var plan = await PlanRevokeAsync(access, ticketId, ticketId == null ? fromUserId : null, items);
            if (plan.HolderUserId != fromUserId)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
            }
            await EnsureAssigneeAsync(access, toUserId, RoleConstants.ROLE_DATA);
            if (plan.Rows.Count > AssignmentConst.DATA_TICKET_MAX_DOCUMENTS)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorTicketTooLarge);
            }
            return plan;
        }

        public async Task<QaOwnershipChangePlan> PlanQaRevokeAsync(OperationAccess access, int ticketId, List<AssignmentItem>? items)
        {
            access.Project.EnsureQaEnabled();
            var projectId = access.Project.Id;
            var documentTypeId = access.DocumentType.Id;
            var ownership = await _assignmentRepository.FindTicketByIdAsync(ticketId);
            if (ownership == null || ownership.ProjectId != projectId || ownership.DocumentTypeId != documentTypeId || ownership.Role != RoleConstants.ROLE_QA)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorTicketNotFound);
            }
            ownership.EnsureActive();

            // Không gửi nút = lấy cả phụ trách; gửi nút thì mỗi hộp / hồ sơ phải nằm trong phụ trách (hộp = mọi hồ sơ phụ trách của hộp đó)
            var ownedItems = await _assignmentRepository.GetTicketItemsAsync(ownership.Id);
            var removedItems = ownedItems;
            if (items is { Count: > 0 })
            {
                List<AssignmentItem> foreignItems = [];
                HashSet<int> removedItemIds = [];
                foreach (var item in NormalizeItems(items))
                {
                    var matchedItems = ownedItems
                        .Where(owned => IsItemNode(owned.Box, owned.ProfileRange, item))
                        .ToList();
                    if (matchedItems.Count == 0)
                    {
                        foreignItems.Add(item);
                    }
                    removedItemIds.UnionWith(matchedItems.Select(owned => owned.Id));
                }
                if (foreignItems.Count > 0)
                {
                    throw new UserFriendlyException(ErrorCodes.BadRequest,
                        $"Hộp / hồ sơ không thuộc phụ trách: {string.Join(", ", foreignItems.Select(item => item.ProfileRange == null ? item.Box : $"{item.Box} / {item.ProfileRange}"))}");
                }
                removedItems = ownedItems.Where(owned => removedItemIds.Contains(owned.Id)).ToList();
            }

            // K4 giảm theo mọi văn bản QA đó giữ trong nút bị lấy (cả văn bản đã đạt); chỉ văn bản chưa đạt bị lấy khỏi QA đó (14.4)
            var rows = await _assignmentRepository.GetHolderRowsAsync(projectId, documentTypeId, RoleConstants.ROLE_QA, ownership.AssigneeUserId,
                removedItems.Select(item => new AssignmentItem(item.Box, item.ProfileRange ?? "")).ToList());
            var unfinishedRows = rows.Where(row => row.StatusQa != SubmissionConst.QA_PASSED).ToList();
            if (removedItems.Count == 0 && unfinishedRows.Count == 0)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorNothingToRevoke);
            }
            return new QaOwnershipChangePlan(ownership, removedItems, removedItems.Count == ownedItems.Count, rows.Count, unfinishedRows);
        }

        public async Task<QaOwnershipChangePlan> PlanQaTransferAsync(OperationAccess access, int ticketId, string toUserId, List<AssignmentItem>? items)
        {
            await EnsureNotQaSamplingAsync(access.Project.Id);
            var plan = await PlanQaRevokeAsync(access, ticketId, items);
            var projectId = access.Project.Id;
            var documentTypeId = access.DocumentType.Id;
            if (plan.Ownership.AssigneeUserId == toUserId)
            {
                throw new UserFriendlyException(ErrorCodes.BadRequest, "Người nhận phải khác người chuyển");
            }
            await EnsureAssigneeAsync(access, toUserId, RoleConstants.ROLE_QA);

            // Người nhận không được chấm văn bản mình từng kiểm hoặc đang giữ nhập liệu
            var unfinishedIds = plan.UnfinishedRows.Select(row => row.SubmissionId).ToHashSet();
            var removedNodes = plan.RemovedItems.Select(item => new AssignmentItem(item.Box, item.ProfileRange ?? "")).ToList();
            if ((await _assignmentRepository.GetSubmissionIdsCheckedByAsync([.. unfinishedIds], toUserId)).Count > 0
                || (await _assignmentRepository.GetHolderRowsAsync(projectId, documentTypeId, RoleConstants.ROLE_DATA, toUserId, removedNodes))
                    .Any(row => unfinishedIds.Contains(row.SubmissionId)))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaSameAsEntry);
            }

            // Nút đang chuyển chỉ được thuộc phụ trách nguồn; phụ trách sẵn có của người nhận ở nút khác thì gộp vào
            var removedNodeKeys = plan.RemovedItems.Select(item => ToNodeKey(item.Box, item.ProfileRange ?? "")).ToHashSet();
            var ownerships = await _assignmentRepository.GetActiveQaOwnershipsAsync(projectId, documentTypeId);
            if (ownerships.Any(owner => owner.TicketId != plan.Ownership.Id && removedNodeKeys.Contains(ToNodeKey(owner.Box, owner.ProfileRange))))
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorAssignmentConflict);
            }
            if (plan.UnfinishedRows.Count > QaAssignmentConst.TICKET_MAX_DOCUMENTS)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorQaTicketTooLarge);
            }
            return plan with { TargetOwnershipTicketId = ownerships.FirstOrDefault(owner => owner.QaUserId == toUserId)?.TicketId };
        }

        // Nhả các nút khỏi phụ trách nguồn và xoá văn bản chưa đạt của QA đó; trả số văn bản xoá thật
        public async Task<int> ReleaseQaOwnershipAsync(QaOwnershipChangePlan plan, string? modifiedBy, DateTime now)
        {
            if (plan.IsAllNodesRemoved)
            {
                plan.Ownership.Cancel(modifiedBy, now);
            }
            else
            {
                // K4: phụ trách còn nút thì giảm số bằng UPDATE, không qua DecreaseDocuments (về 0 sẽ tự CANCELLED)
                _assignmentRepository.RemoveTicketItems(plan.RemovedItems);
                await _assignmentRepository.DecreaseOwnershipDocumentsAsync(plan.Ownership.Id, plan.RemovedDocuments, modifiedBy, now);
            }

            // K3: đợt ACTIVE về 0 → Cancel; còn văn bản và đều đã đạt → Pass; đợt PASSED / REJECTED chỉ giảm số
            var rowsByBatch = plan.UnfinishedRows.GroupBy(row => row.TicketId).ToDictionary(group => group.Key, group => group.ToList());
            var batches = await _assignmentRepository.FindQaBatchesAsync([.. rowsByBatch.Keys]);
            var releasedCount = 0;
            foreach (var batch in batches)
            {
                var deletedCount = await _assignmentRepository.DeleteUnfinishedHoldersAsync(RoleConstants.ROLE_QA, plan.Ownership.AssigneeUserId,
                    rowsByBatch[batch.Id].Select(row => row.SubmissionId).ToList());
                if (deletedCount == 0)
                {
                    continue;
                }
                releasedCount += deletedCount;
                await _assignmentRepository.DecreaseQaBatchDocumentsAsync(batch.Id, deletedCount, modifiedBy, now);
                if (batch.Status != QaAssignmentConst.TICKET_STATUS_ACTIVE)
                {
                    continue;
                }
                // batch đọc trước lệnh UPDATE nên DocumentCount còn là số cũ
                if (batch.DocumentCount <= deletedCount)
                {
                    batch.Cancel(modifiedBy, now);
                }
                else if (await _assignmentRepository.CountNotPassedInQaBatchAsync(batch.Id) == 0)
                {
                    batch.Pass(modifiedBy, now);
                }
            }
            return releasedCount;
        }

        // Người nhận phải là thành viên đang hoạt động đúng vai trò của cặp (811)
        private async Task EnsureAssigneeAsync(OperationAccess access, string assigneeUserId, string role)
        {
            _ = await _assignmentRepository.FindActiveMemberAsync(access.Project.Id, access.DocumentType.Id, assigneeUserId, role)
                ?? throw new UserFriendlyException(ErrorCodes.OperationErrorAssigneeNotMember);
        }
    }

    public record AssignmentItem(string Box, string? ProfileRange);

    public record QaReviewerChange(List<string> AssignedDataUserIds, List<string> UnassignedDataUserIds, int UnchangedCount,
        List<QaTicket> ReadyTickets, List<QaTicket> CancelledTickets);

    public record AssignmentNode(string Box, string ProfileRange);

    public record AssignmentSubmissionRow(int SubmissionId, string Box, string ProfileRange, int StatusCheck, int StatusQa,
        string? DataHolderUserId, string? QaHolderUserId);

    public record AssignmentHolderRow(int SubmissionId, int TicketId, string Box, string ProfileRange, int StatusCheck, int StatusQa);

    public record QaOwnership(int TicketId, string QaUserId, string Box, string ProfileRange);

    public record SampleSourceRow(int SubmissionId, int StatusCheck, int StatusQa);

    public record QaResultOnEntry(AssignmentTicket Ticket, string HolderUserId, string? ReleaseReason);

    public record AssignmentConflict(string Box, string ProfileRange, string HolderUserId, int DocumentCount, bool IsOwner);

    public record AssignmentPlan
    {
        public string Role { get; init; } = String.Empty;
        public string AssigneeUserId { get; init; } = String.Empty;
        public List<AssignmentNode> Nodes { get; init; } = [];
        public List<AssignmentItem> EmptyItems { get; init; } = [];
        public int TotalDocuments { get; init; }
        public List<int> NewSubmissionIds { get; init; } = [];
        public int DoneDocuments { get; init; }
        public int AlreadyHeldDocuments { get; init; }
        public int ConflictDocuments { get; init; }
        public int LaterDocuments { get; init; }
        public int SameAsEntryDocuments { get; init; }
        public int ReturnedToSameDocuments { get; init; }
        public int KeptByHolderDocuments { get; init; }
        public List<AssignmentConflict> Conflicts { get; init; } = [];
        public List<AssignmentNode> NewOwnedNodes { get; init; } = [];
        public int? OwnershipTicketId { get; init; }
    }

    public record BulkAssignee(string UserId, int? Quantity);

    public record ProductivityDayRow(string UserId, DateTime Day, int Documents);

    public record DataBacklogRow(string UserId, int Documents);

    public record AssigneeSpeed(string UserId, double DocumentsPerDay, string Source, double BacklogDays);

    public record BulkAssignmentPool
    {
        public string Role { get; init; } = String.Empty;
        public List<AssignmentSubmissionRow> CandidateRows { get; init; } = [];
        public bool CanUseBox { get; init; }
        public bool CanUseProfile { get; init; }
        public int AvailableBoxes { get; init; }
        public int AvailableProfiles { get; init; }
        public int InPoolDocuments { get; init; }
        public int DoneDocuments { get; init; }
    }

    public record BulkAssignmentPerson
    {
        public string UserId { get; init; } = String.Empty;
        public List<AssignmentSubmissionRow> Rows { get; init; } = [];
        public int Units { get; init; }
        public bool OverLimit { get; init; }
        public string? RangeLabel { get; init; }
        public AssigneeSpeed? Speed { get; init; }
    }

    public record BulkAssignmentPlan
    {
        public BulkAssignmentPool Pool { get; init; } = new();
        public List<BulkAssignmentPerson> Persons { get; init; } = [];
        public int UnassignedDocuments { get; init; }
        public int SkippedSameAsEntry { get; init; }
        public string PreviewToken { get; init; } = String.Empty;
    }

    public record AssignmentChangePlan(string HolderUserId, List<AssignmentTicket> Tickets, List<AssignmentHolderRow> Rows);

    public record QaOwnershipChangePlan(AssignmentTicket Ownership, List<AssignmentTicketItem> RemovedItems, bool IsAllNodesRemoved, int RemovedDocuments,
        List<AssignmentHolderRow> UnfinishedRows, int? TargetOwnershipTicketId = null);
}
