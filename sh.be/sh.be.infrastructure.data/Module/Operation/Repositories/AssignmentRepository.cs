using EFCore.BulkExtensions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Construction.QaAssignments.Entities;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Operation.Assignments.Entities;
using sh.be.domain.Module.Operation.Assignments.Repositories;
using sh.be.domain.Module.Operation.Assignments.Services;
using sh.be.domain.Module.Operation.ProjectMembers.Entities;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Auth;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.Constants.Operation;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.infrastructure.data.Module.Operation.Repositories
{
    public class AssignmentRepository : IAssignmentRepository
    {
        private readonly ShDbContext _shDbContext;

        public AssignmentRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        public async Task LockPairAsync(int projectId, int documentTypeId)
        {
            try
            {
                await _shDbContext.Database.ExecuteSqlRawAsync(SqlServerConst.LOCK_PAIR_SQL, projectId, documentTypeId);
            }
            catch (SqlException ex) when (ex.Number == ExternalErrorCodes.SqlLockTimeout)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorAssignmentConflict);
            }
        }

        public Task<ProjectMember?> FindActiveMemberAsync(int projectId, int documentTypeId, string userId, string role)
        {
            return _shDbContext.ProjectMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId && m.UserId == userId
                    && m.Role == role && m.IsActive);
        }

        public Task<ProjectMember?> FindMemberAsync(int projectId, int documentTypeId, string userId, string role)
        {
            return _shDbContext.ProjectMembers
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId && m.UserId == userId && m.Role == role);
        }

        public Task<List<QaReviewerAssignment>> GetReviewerAssignmentsAsync(int projectId, int documentTypeId, IReadOnlyCollection<string> dataUserIds)
        {
            return _shDbContext.QaReviewerAssignments
                .Where(a => a.ProjectId == projectId && a.DocumentTypeId == documentTypeId && dataUserIds.Contains(a.DataUserId))
                .ToListAsync();
        }

        public void AddReviewerAssignment(QaReviewerAssignment assignment)
        {
            _shDbContext.QaReviewerAssignments.Add(assignment);
        }

        public Task<string?> FindSampleReviewerAsync(int projectId, int documentTypeId, string dataUserId)
        {
            return _shDbContext.QaReviewerAssignments
                .AsNoTracking()
                .Where(a => a.ProjectId == projectId && a.DocumentTypeId == documentTypeId && a.DataUserId == dataUserId)
                .Select(a => (string?)a.QaUserId)
                .FirstOrDefaultAsync();
        }

        // Văn bản của cặp kèm người giữ Data / QA; boxes null thì lấy cả cặp
        public Task<List<AssignmentSubmissionRow>> GetSubmissionRowsAsync(int projectId, int documentTypeId, List<string>? boxes)
        {
            return (from s in _shDbContext.Submissions.AsNoTracking()
                    where s.ProjectId == projectId && s.DocumentTypeId == documentTypeId && (boxes == null || boxes.Contains(s.Box))
                    join dataHolder in _shDbContext.SubmissionUsers.Where(u => u.Role == RoleConstants.ROLE_DATA) on s.Id equals dataHolder.SubmissionId into dataHolders
                    from dataHolder in dataHolders.DefaultIfEmpty()
                    join qaHolder in _shDbContext.SubmissionUsers.Where(u => u.Role == RoleConstants.ROLE_QA) on s.Id equals qaHolder.SubmissionId into qaHolders
                    from qaHolder in qaHolders.DefaultIfEmpty()
                    select new AssignmentSubmissionRow(s.Id, s.Box, s.ProfileRange, s.StatusCheck, s.StatusQa,
                        dataHolder == null ? null : dataHolder.UserId, qaHolder == null ? null : qaHolder.UserId))
                .ToListAsync();
        }

        public async Task<HashSet<int>> GetSubmissionIdsCheckedByAsync(List<int> submissionIds, string userId)
        {
            HashSet<int> checkedIds = [];
            foreach (var submissionIdChunk in submissionIds.Chunk(AssignmentConst.ID_CHUNK_SIZE))
            {
                checkedIds.UnionWith(await _shDbContext.SubmissionLogs
                    .AsNoTracking()
                    .Where(l => submissionIdChunk.Contains(l.SubmissionId) && l.UserId == userId)
                    .Select(l => l.SubmissionId)
                    .Distinct()
                    .ToListAsync());
            }
            return checkedIds;
        }

        // Cặp (văn bản, người) mà người đó từng kiểm văn bản, chỉ xét trong danh sách người cho trước
        public async Task<HashSet<(int SubmissionId, string UserId)>> GetSubmissionCheckersAsync(List<int> submissionIds, List<string> userIds)
        {
            HashSet<(int SubmissionId, string UserId)> checkers = [];
            foreach (var submissionIdChunk in submissionIds.Chunk(AssignmentConst.ID_CHUNK_SIZE))
            {
                var chunkCheckers = await _shDbContext.SubmissionLogs
                    .AsNoTracking()
                    .Where(l => submissionIdChunk.Contains(l.SubmissionId) && userIds.Contains(l.UserId))
                    .Select(l => new { l.SubmissionId, l.UserId })
                    .Distinct()
                    .ToListAsync();
                checkers.UnionWith(chunkCheckers.Select(checker => (checker.SubmissionId, checker.UserId)));
            }
            return checkers;
        }

        // Số văn bản mỗi người kiểm lần đầu theo từng ngày, mọi dự án, trong [fromDate, toDate)
        public List<ProductivityDayRow> GetProductivityDays(List<string> userIds, DateTime fromDate, DateTime toDate)
        {
            return _shDbContext.SubmissionLogs
                .AsNoTracking()
                .Where(l => userIds.Contains(l.UserId) && l.OldStatus == SubmissionConst.NOT_CHECKED && l.CreatedDate >= fromDate && l.CreatedDate < toDate)
                .GroupBy(l => new { l.UserId, Day = l.CreatedDate!.Value.Date })
                .Select(g => new ProductivityDayRow(g.Key.UserId, g.Key.Day, g.Count()))
                .ToList();
        }

        // Số văn bản Data mỗi người đang giữ lúc 0 giờ ở mọi dự án: nhận trước 0 giờ và còn chưa kiểm, hoặc mới kiểm trong hôm nay
        public List<DataBacklogRow> GetDataBacklogs(List<string> userIds, DateTime dayStart)
        {
            return (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                    join s in _shDbContext.Submissions.AsNoTracking() on u.SubmissionId equals s.Id
                    where u.Role == RoleConstants.ROLE_DATA && userIds.Contains(u.UserId) && u.CreatedDate < dayStart
                        && (s.StatusCheck != SubmissionConst.CHECKED
                            || _shDbContext.SubmissionLogs.Any(l => l.SubmissionId == s.Id && l.UserId == u.UserId && l.CreatedDate >= dayStart
                                && l.OldStatus != SubmissionConst.CHECKED))
                    group u by u.UserId into g
                    select new DataBacklogRow(g.Key, g.Count()))
                .ToList();
        }

        public Task<List<QaOwnership>> GetActiveQaOwnershipsAsync(int projectId, int documentTypeId)
        {
            return (from t in _shDbContext.AssignmentTickets.AsNoTracking()
                    where t.ProjectId == projectId && t.DocumentTypeId == documentTypeId && t.Role == RoleConstants.ROLE_QA
                        && t.Status == AssignmentConst.STATUS_ACTIVE
                    join i in _shDbContext.AssignmentTicketItems on t.Id equals i.AssignmentTicketId
                    select new QaOwnership(t.Id, t.AssigneeUserId, i.Box, i.ProfileRange ?? ""))
                .ToListAsync();
        }

        // Văn bản Đã kiểm, Chưa QA, chưa ai giữ QA của cặp nằm trong nút QA đó đang phụ trách, theo Id
        public Task<List<Submission>> GetWaitingQaSubmissionsInOwnedNodesAsync(int projectId, int documentTypeId, string qaUserId)
        {
            var ownedItems = from t in _shDbContext.AssignmentTickets
                             where t.ProjectId == projectId && t.DocumentTypeId == documentTypeId && t.Role == RoleConstants.ROLE_QA
                                 && t.Status == AssignmentConst.STATUS_ACTIVE && t.AssigneeUserId == qaUserId
                             join i in _shDbContext.AssignmentTicketItems on t.Id equals i.AssignmentTicketId
                             select i;
            return _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId && s.DocumentTypeId == documentTypeId
                    && s.StatusCheck == SubmissionConst.CHECKED && s.StatusQa == SubmissionConst.QA_NOT_REVIEWED
                    && !_shDbContext.SubmissionUsers.Any(u => u.SubmissionId == s.Id && u.Role == RoleConstants.ROLE_QA)
                    && ownedItems.Any(i => i.Box == s.Box && (i.ProfileRange ?? "") == s.ProfileRange))
                .OrderBy(s => s.Id)
                .ToListAsync();
        }

        public Task<bool> IsQaSamplingEnabledAsync(int projectId)
        {
            return _shDbContext.QaSamplingConfigs.AnyAsync(c => c.ProjectId == projectId && c.IsEnabled);
        }

        public Task<bool> HasActiveQaOwnershipAsync(int projectId)
        {
            return _shDbContext.AssignmentTickets.AnyAsync(t => t.ProjectId == projectId && t.Role == RoleConstants.ROLE_QA && t.Status == AssignmentConst.STATUS_ACTIVE);
        }

        public Task<AssignmentTicket?> FindTicketByIdAsync(int id)
        {
            return _shDbContext.AssignmentTickets.FirstOrDefaultAsync(t => t.Id == id);
        }

        public Task<List<SampleSourceRow>> GetDataTicketDocumentsAsync(int dataTicketId)
        {
            return (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                    join s in _shDbContext.Submissions.AsNoTracking() on u.SubmissionId equals s.Id
                    where u.TicketId == dataTicketId && u.Role == RoleConstants.ROLE_DATA
                    orderby s.Id
                    select new SampleSourceRow(s.Id, s.StatusCheck, s.StatusQa))
                .ToListAsync();
        }

        public Task<List<SubmissionUser>> GetDataHoldersOfTicketAsync(int dataTicketId)
        {
            return _shDbContext.SubmissionUsers
                .Where(u => u.TicketId == dataTicketId && u.Role == RoleConstants.ROLE_DATA && _shDbContext.Submissions.Any(s => s.Id == u.SubmissionId))
                .ToListAsync();
        }

        public Task<List<QaTicket>> GetSampleTicketsByDataTicketsAsync(IReadOnlyCollection<int> dataTicketIds)
        {
            return _shDbContext.QaTickets
                .Where(t => t.Mode == QaAssignmentConst.MODE_SAMPLE && t.DataTicketId != null && dataTicketIds.Contains(t.DataTicketId.Value)
                    && t.Status != QaAssignmentConst.TICKET_STATUS_CANCELLED)
                .ToListAsync();
        }

        public Task<List<QaTicket>> GetWaitingSampleTicketsOfEntryUserAsync(int projectId, int documentTypeId, string entryUserId)
        {
            return _shDbContext.QaTickets
                .Where(t => t.ProjectId == projectId && t.DocumentTypeId == documentTypeId && t.Mode == QaAssignmentConst.MODE_SAMPLE
                    && t.Status == QaAssignmentConst.TICKET_STATUS_WAITING
                    && _shDbContext.AssignmentTickets.Any(a => a.Id == t.DataTicketId && a.AssigneeUserId == entryUserId && a.Role == RoleConstants.ROLE_DATA))
                .ToListAsync();
        }

        public Task<List<AssignmentTicket>> GetActiveDataTicketsAsync(int projectId, int documentTypeId, string entryUserId)
        {
            return _shDbContext.AssignmentTickets
                .Where(t => t.ProjectId == projectId && t.DocumentTypeId == documentTypeId && t.AssigneeUserId == entryUserId
                    && t.Role == RoleConstants.ROLE_DATA && t.Status == AssignmentConst.STATUS_ACTIVE)
                .OrderBy(t => t.Id)
                .ToListAsync();
        }

        public Task<QaTicket?> FindOpenQaBatchAsync(int projectId, int documentTypeId, string qaUserId, int addedCount)
        {
            return _shDbContext.QaTickets
                .Where(t => t.ProjectId == projectId && t.DocumentTypeId == documentTypeId && t.QaUserId == qaUserId
                    && t.Mode == QaAssignmentConst.MODE_FULL && t.Status == QaAssignmentConst.TICKET_STATUS_ACTIVE
                    && t.DocumentCount + addedCount <= QaAssignmentConst.TICKET_MAX_DOCUMENTS
                    && !_shDbContext.SubmissionUsers.Any(u => u.TicketId == t.Id && u.Role == RoleConstants.ROLE_QA
                        && _shDbContext.SubmissionQaLogs.Any(l => l.SubmissionId == u.SubmissionId && l.CreatedDate >= u.CreatedDate)))
                .OrderByDescending(t => t.Id)
                .FirstOrDefaultAsync();
        }

        public void AddTicket(AssignmentTicket ticket)
        {
            _shDbContext.AssignmentTickets.Add(ticket);
        }

        public void AddTicketItems(List<AssignmentTicketItem> items)
        {
            _shDbContext.AssignmentTicketItems.AddRange(items);
        }

        public void AddQaTicket(QaTicket qaTicket)
        {
            _shDbContext.QaTickets.Add(qaTicket);
        }

        public Task AddHoldersAsync(List<SubmissionUser> holders)
        {
            try
            {
                _shDbContext.BulkInsert(holders, new BulkConfig
                {
                    BatchSize = SubmissionConst.BULK_BATCH_SIZE,
                    BulkCopyTimeout = SubmissionConst.BULK_TIMEOUT_SECONDS,
                });
                return Task.CompletedTask;
            }
            catch (SqlException ex) when (ex.Number is ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation)
            {
                throw new UserFriendlyException(ErrorCodes.OperationErrorAssignmentConflict);
            }
        }

        // Dòng người giữ văn bản theo vai trò (tracked), null nếu chưa giao
        public Task<SubmissionUser?> FindHolderAsync(int submissionId, string role)
        {
            return _shDbContext.SubmissionUsers.FirstOrDefaultAsync(u => u.SubmissionId == submissionId && u.Role == role);
        }

        // Xoá cứng dòng người giữ, văn bản về pool
        public void DeleteHolder(SubmissionUser holder)
        {
            _shDbContext.SubmissionUsers.Remove(holder);
        }

        // Mọi dòng người giữ (Data, QA) của các văn bản (tracked), chia lô để danh sách Id lớn (import) không vượt giới hạn tham số
        public async Task<List<SubmissionUser>> GetHoldersAsync(List<int> submissionIds)
        {
            List<SubmissionUser> holders = [];
            foreach (var submissionIdChunk in submissionIds.Chunk(AssignmentConst.ID_CHUNK_SIZE))
            {
                holders.AddRange(await _shDbContext.SubmissionUsers.Where(u => submissionIdChunk.Contains(u.SubmissionId)).ToListAsync());
            }
            return holders;
        }

        // Còn là thành viên chưa gỡ của cặp, không xét bật / tắt
        public Task<bool> IsMemberAsync(int projectId, int documentTypeId, string userId)
        {
            return _shDbContext.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.DocumentTypeId == documentTypeId && m.UserId == userId);
        }

        // Đếm văn bản của phiếu nhập liệu chưa xong: dự án có QA = chưa QA đạt, dự án không QA = chưa kiểm
        public Task<int> CountDataNotDoneAsync(int ticketId, bool isQaEnabled)
        {
            return _shDbContext.SubmissionUsers
                .CountAsync(u => u.TicketId == ticketId && u.Role == RoleConstants.ROLE_DATA
                    && _shDbContext.Submissions.Any(s => s.Id == u.SubmissionId
                        && (isQaEnabled ? s.StatusQa != SubmissionConst.QA_PASSED : s.StatusCheck != SubmissionConst.CHECKED)));
        }

        // Chốt phiếu DONE khi phiếu còn ACTIVE, trả số dòng đã đổi
        public Task<int> TryMarkDoneAsync(int ticketId, DateTime doneAt)
        {
            return _shDbContext.AssignmentTickets
                .Where(t => t.Id == ticketId && t.Status == AssignmentConst.STATUS_ACTIVE)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.Status, AssignmentConst.STATUS_DONE)
                    .SetProperty(t => t.DoneAt, doneAt)
                    .SetProperty(t => t.ModifiedDate, doneAt));
        }

        // Văn bản một người đang giữ theo vai trò trong các hộp / hồ sơ đã chọn (hồ sơ null = cả hộp), kèm trạng thái kiểm / QA
        public async Task<List<AssignmentHolderRow>> GetHolderRowsAsync(int projectId, int documentTypeId, string role, string userId, List<AssignmentItem> items)
        {
            // Lấy mọi văn bản người này giữ trong cặp rồi so nút ở C# bằng khoá ToMatchKey: SQL không coi dạng chữ Việt dựng sẵn và tổ hợp là một
            var holderRows = await (from u in _shDbContext.SubmissionUsers.AsNoTracking()
                                    where u.ProjectId == projectId && u.DocumentTypeId == documentTypeId && u.Role == role && u.UserId == userId
                                    join s in _shDbContext.Submissions on u.SubmissionId equals s.Id
                                    select new AssignmentHolderRow(s.Id, u.TicketId, s.Box, s.ProfileRange, s.StatusCheck, s.StatusQa))
                .ToListAsync();
            var wholeBoxKeys = items.Where(item => item.ProfileRange == null).Select(item => AssignmentDomainService.ToMatchKey(item.Box)).ToHashSet();
            var profileKeys = items.Where(item => item.ProfileRange != null)
                .Select(item => AssignmentDomainService.ToNodeKey(item.Box, item.ProfileRange!)).ToHashSet();
            return holderRows
                .Where(row => wholeBoxKeys.Contains(AssignmentDomainService.ToMatchKey(row.Box))
                    || profileKeys.Contains(AssignmentDomainService.ToNodeKey(row.Box, row.ProfileRange ?? "")))
                .ToList();
        }

        // Xoá cứng dòng người giữ chưa xong việc (Data: chưa kiểm, QA: chưa đạt), điều kiện xét lại lúc xoá; trả số dòng xoá thật
        public async Task<int> DeleteUnfinishedHoldersAsync(string role, string userId, List<int> submissionIds)
        {
            // UPDLOCK đọc trạng thái đã commit và giữ khoá tới hết transaction: Check đang ghi dở thì chờ nó xong, Check tới sau thì chờ lệnh này
            // (DB bật READ_COMMITTED_SNAPSHOT, đọc thường sẽ thấy bản cũ "chưa kiểm" và xoá nhầm văn bản vừa kiểm)
            var lockedSubmissions = _shDbContext.Submissions.FromSqlRaw(SqlServerConst.LOCK_SUBMISSIONS_SQL);
            var unfinishedSubmissions = role == RoleConstants.ROLE_DATA
                ? lockedSubmissions.Where(s => s.StatusCheck == SubmissionConst.NOT_CHECKED)
                : lockedSubmissions.Where(s => s.StatusQa != SubmissionConst.QA_PASSED);
            var deletedCount = 0;
            foreach (var submissionIdChunk in submissionIds.Chunk(AssignmentConst.ID_CHUNK_SIZE))
            {
                deletedCount += await _shDbContext.SubmissionUsers
                    .Where(u => u.Role == role && u.UserId == userId && submissionIdChunk.Contains(u.SubmissionId)
                        && unfinishedSubmissions.Any(s => s.Id == u.SubmissionId))
                    .ExecuteDeleteAsync();
            }
            return deletedCount;
        }

        // Các nút của một phiếu (tracked)
        public Task<List<AssignmentTicketItem>> GetTicketItemsAsync(int ticketId)
        {
            return _shDbContext.AssignmentTicketItems.Where(i => i.AssignmentTicketId == ticketId).ToListAsync();
        }

        // Xoá cứng các nút khỏi phiếu
        public void RemoveTicketItems(List<AssignmentTicketItem> items)
        {
            _shDbContext.AssignmentTicketItems.RemoveRange(items);
        }

        // Các đợt QA theo id (tracked)
        public Task<List<QaTicket>> FindQaBatchesAsync(List<int> qaTicketIds)
        {
            return _shDbContext.QaTickets.Where(t => qaTicketIds.Contains(t.Id)).ToListAsync();
        }

        // Đếm văn bản trong đợt QA chưa đạt
        public Task<int> CountNotPassedInQaBatchAsync(int qaTicketId)
        {
            return _shDbContext.SubmissionUsers
                .CountAsync(u => u.TicketId == qaTicketId && u.Role == RoleConstants.ROLE_QA
                    && _shDbContext.Submissions.Any(s => s.Id == u.SubmissionId && s.StatusQa != SubmissionConst.QA_PASSED));
        }

        // Giảm số văn bản của đợt QA (entity không có hàm giảm), không xuống dưới 0
        public Task<int> DecreaseQaBatchDocumentsAsync(int qaTicketId, int count, string? modifiedBy, DateTime modifiedDate)
        {
            return _shDbContext.QaTickets
                .Where(t => t.Id == qaTicketId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.DocumentCount, t => t.DocumentCount > count ? t.DocumentCount - count : 0)
                    .SetProperty(t => t.ModifiedBy, modifiedBy)
                    .SetProperty(t => t.ModifiedDate, modifiedDate));
        }

        // Giảm số văn bản của phụ trách QA còn nút mà không tự CANCELLED như DecreaseDocuments, không xuống dưới 0
        public Task<int> DecreaseOwnershipDocumentsAsync(int ticketId, int count, string? modifiedBy, DateTime modifiedDate)
        {
            return _shDbContext.AssignmentTickets
                .Where(t => t.Id == ticketId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.DocumentCount, t => t.DocumentCount > count ? t.DocumentCount - count : 0)
                    .SetProperty(t => t.ModifiedBy, modifiedBy)
                    .SetProperty(t => t.ModifiedDate, modifiedDate));
        }
    }
}
