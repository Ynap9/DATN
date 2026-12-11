using EFCore.BulkExtensions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.Construction.Projects.Services;
using sh.be.domain.Module.Construction.Submissions.Entities;
using sh.be.domain.Module.Construction.Submissions.Repositories;
using sh.be.domain.Module.Construction.Submissions.Services;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.Construction;
using sh.be.shared.Constants.Db;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;

namespace sh.be.infrastructure.data.Module.Construction.Repositories
{
    public class SubmissionRepository : ISubmissionRepository
    {
        private readonly ShDbContext _shDbContext;

        public SubmissionRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        // Đánh dấu đã ký mọi văn bản cùng dự án và cùng link PDF với văn bản đại diện, chỉ khi dự án còn ở trạng thái ký được
        public async Task<int> MarkSignedByFileUrlAsync(int representativeSubmissionId, int signingBatchId, string signedObjectKey, DateTime signedDate, IReadOnlyCollection<int> signableProjectStatuses)
        {
            var source = await _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.Id == representativeSubmissionId)
                .Select(s => new { s.ProjectId, s.FileUrlS3Object })
                .FirstOrDefaultAsync();
            if (source == null)
            {
                return 0;
            }

            return await _shDbContext.Submissions
                .Where(s => s.ProjectId == source.ProjectId && s.FileUrlS3Object == source.FileUrlS3Object
                    && _shDbContext.Projects.Any(p => p.Id == s.ProjectId && signableProjectStatuses.Contains(p.Status)))
                .ExecuteUpdateAsync(set => set
                    .SetProperty(s => s.SignedObjectKey, signedObjectKey)
                    .SetProperty(s => s.SignedDate, signedDate)
                    .SetProperty(s => s.SigningBatchId, signingBatchId));
        }

        // Gom văn bản chưa xoá của dự án theo link PDF: nhiều văn bản cùng link là 1 file trên kho
        public Task<List<ProjectStorageLinkState>> GetStorageLinkStatesAsync(int projectId)
        {
            return _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId)
                .GroupBy(s => s.FileUrlS3Object)
                .Select(g => new ProjectStorageLinkState(g.Key, g.Count(), g.Count(s => s.SignedObjectKey != null), g.Count(s => s.SourceReleasedDate != null)))
                .ToListAsync();
        }

        // Đọc lại trạng thái một link ngay trước khi xoá file gốc: lô ký có thể vừa bị xoá hoặc vừa có văn bản mới cùng link
        public Task<ProjectStorageLinkState?> FindStorageLinkStateAsync(int projectId, string fileUrl)
        {
            return _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId && s.FileUrlS3Object == fileUrl)
                .GroupBy(s => s.FileUrlS3Object)
                .Select(g => new ProjectStorageLinkState(g.Key, g.Count(), g.Count(s => s.SignedObjectKey != null), g.Count(s => s.SourceReleasedDate != null)))
                .FirstOrDefaultAsync();
        }

        // Đánh dấu đã giải phóng file gốc mọi văn bản đã ký của dự án cùng link
        public Task<int> MarkSourceReleasedByFileUrlAsync(int projectId, string fileUrl, DateTime releasedDate)
        {
            return _shDbContext.Submissions
                .Where(s => s.ProjectId == projectId && s.FileUrlS3Object == fileUrl && s.SignedObjectKey != null && s.SourceReleasedDate == null)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.SourceReleasedDate, releasedDate));
        }

        public Task<bool> AnySourceReleasedBySigningBatchAsync(int signingBatchId)
        {
            return _shDbContext.Submissions.AnyAsync(s => s.SigningBatchId == signingBatchId && s.SourceReleasedDate != null);
        }

        public Task<bool> IsSourceReleasedAsync(int submissionId)
        {
            return _shDbContext.Submissions.AnyAsync(s => s.Id == submissionId && s.SourceReleasedDate != null);
        }

        public Task<List<int>> GetProjectIdsBySigningBatchAsync(int signingBatchId)
        {
            return _shDbContext.Submissions
                .Where(s => s.SigningBatchId == signingBatchId)
                .Select(s => s.ProjectId)
                .Distinct()
                .ToListAsync();
        }

        public Task<int> ClearSignedBySigningBatchAsync(int signingBatchId)
        {
            return _shDbContext.Submissions
                .Where(s => s.SigningBatchId == signingBatchId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(s => s.SignedObjectKey, (string?)null)
                    .SetProperty(s => s.SignedDate, (DateTime?)null)
                    .SetProperty(s => s.SigningBatchId, (int?)null));
        }

        public async Task LockImportAsync(int projectId, int documentTypeId)
        {
            try
            {
                await _shDbContext.Database.ExecuteSqlRawAsync(SqlServerConst.LOCK_PAIR_SQL, projectId, documentTypeId);
            }
            catch (SqlException ex) when (ex.Number == ExternalErrorCodes.SqlLockTimeout)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportInProgress);
            }
        }

        public Task<Submission?> FindByIdAsync(int id)
        {
            return _shDbContext.Submissions.FirstOrDefaultAsync(s => s.Id == id);
        }

        // Đọc 1 văn bản kèm UPDLOCK giữ tới hết transaction: Check / QA / Xoá cùng văn bản chạy lần lượt, request sau đọc trạng thái đã commit
        public Task<Submission?> FindByIdForUpdateAsync(int id)
        {
            return _shDbContext.Submissions
                .FromSqlRaw(SqlServerConst.LOCK_SUBMISSIONS_SQL)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        // Đọc nhiều văn bản kèm UPDLOCK như FindByIdForUpdateAsync, chia lô để danh sách Id lớn (import) không vượt giới hạn tham số
        public async Task<List<Submission>> GetByIdsForUpdateAsync(List<int> ids)
        {
            List<Submission> submissions = [];
            foreach (var idChunk in ids.Chunk(SubmissionConst.ID_CHUNK_SIZE))
            {
                submissions.AddRange(await _shDbContext.Submissions
                    .FromSqlRaw(SqlServerConst.LOCK_SUBMISSIONS_SQL)
                    .Where(s => idChunk.Contains(s.Id))
                    .ToListAsync());
            }
            return submissions;
        }

        public Task<int> SoftDeleteDatasBySubmissionIdsAsync(IReadOnlyCollection<int> submissionIds, string? deletedBy, DateTime deletedDate)
        {
            return _shDbContext.SubmissionDatas
                .Where(sd => submissionIds.Contains(sd.SubmissionId))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sd => sd.Deleted, true)
                    .SetProperty(sd => sd.DeletedBy, deletedBy)
                    .SetProperty(sd => sd.DeletedDate, deletedDate));
        }

        public Task<List<SubmissionData>> GetDatasBySubmissionIdAsync(int submissionId)
        {
            return _shDbContext.SubmissionDatas
                .Where(sd => sd.SubmissionId == submissionId)
                .ToListAsync();
        }

        public void AddDatas(IEnumerable<SubmissionData> datas)
        {
            _shDbContext.SubmissionDatas.AddRange(datas);
        }

        public void AddLog(SubmissionLog log)
        {
            _shDbContext.SubmissionLogs.Add(log);
        }

        public void AddQaLog(SubmissionQaLog log)
        {
            _shDbContext.SubmissionQaLogs.Add(log);
        }

        public void AddQaLogFields(IEnumerable<SubmissionQaLogField> fields)
        {
            _shDbContext.SubmissionQaLogFields.AddRange(fields);
        }

        // Mọi văn bản chưa xoá gắn file này (chỉ đọc)
        public Task<List<Submission>> GetByFileUrlAsync(string fileUrl)
        {
            return _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.FileUrlS3Object == fileUrl)
                .ToListAsync();
        }

        public Task<List<ExistingSubmissionSnapshot>> GetSnapshotsAsync(int projectId, int documentTypeId)
        {
            return _shDbContext.Submissions
                .AsNoTracking()
                .Where(s => s.ProjectId == projectId && s.DocumentTypeId == documentTypeId)
                .Select(s => new ExistingSubmissionSnapshot(s.Id, s.FileName, s.ProfileRange, s.Box, s.StatusCheck, s.StatusQa))
                .ToListAsync();
        }

        public Task<List<SubmissionData>> GetDatasAsync(int projectId, int documentTypeId, IReadOnlyCollection<int> documentFieldIds)
        {
            return Task.FromResult(_shDbContext.SubmissionDatas
                .AsNoTracking()
                .Where(d => d.ProjectId == projectId && d.DocumentTypeId == documentTypeId && documentFieldIds.Contains(d.DocumentFieldId))
                .ToList());
        }

        public Task BulkInsertSubmissionsAsync(IList<Submission> submissions)
        {
            var bulkConfig = CreateBulkConfig();
            bulkConfig.SetOutputIdentity = true;
            return ExecuteBulk(() => _shDbContext.BulkInsert(submissions, bulkConfig));
        }

        public Task BulkInsertDatasAsync(IList<SubmissionData> datas)
        {
            return ExecuteBulk(() => _shDbContext.BulkInsert(datas, CreateBulkConfig()));
        }

        public Task BulkUpdateDatasAsync(IList<SubmissionData> datas)
        {
            var bulkConfig = CreateBulkConfig();
            bulkConfig.PropertiesToInclude =
            [
                nameof(SubmissionData.Id),
                nameof(SubmissionData.Data),
                nameof(SubmissionData.IndexGoogleSheet),
                nameof(SubmissionData.ModifiedBy),
                nameof(SubmissionData.ModifiedDate),
            ];
            return ExecuteBulk(() => _shDbContext.BulkUpdate(datas, bulkConfig));
        }

        // Ghi người / lúc sửa cho các văn bản import vừa đổi ô, chia lô để danh sách Id lớn không vượt giới hạn tham số
        public async Task MarkDataModifiedAsync(IEnumerable<int> submissionIds, string? modifiedBy, DateTime modifiedDate)
        {
            foreach (var idChunk in submissionIds.Distinct().Chunk(SubmissionConst.ID_CHUNK_SIZE))
            {
                await _shDbContext.Submissions
                    .Where(s => idChunk.Contains(s.Id))
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(s => s.ModifiedBy, modifiedBy)
                        .SetProperty(s => s.ModifiedDate, modifiedDate));
            }
        }

        private static BulkConfig CreateBulkConfig()
        {
            return new BulkConfig
            {
                BatchSize = SubmissionConst.BULK_BATCH_SIZE,
                BulkCopyTimeout = SubmissionConst.BULK_TIMEOUT_SECONDS,
            };
        }

        private static Task ExecuteBulk(Action bulkOperation)
        {
            try
            {
                bulkOperation();
                return Task.CompletedTask;
            }
            catch (SqlException ex) when (ex.Number is ExternalErrorCodes.SqlUniqueIndexViolation or ExternalErrorCodes.SqlUniqueConstraintViolation)
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorImportInProgress);
            }
        }
    }
}
