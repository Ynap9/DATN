using Microsoft.EntityFrameworkCore;
using sh.be.domain.Module.DigitalSignature.Entities;
using sh.be.domain.Module.DigitalSignature.Repositories;
using sh.be.infrastructure.data.Persistence.Db;
using sh.be.shared.Constants.DigitalSignature;

namespace sh.be.infrastructure.data.Module.DigitalSignature.Repositories
{
    public class SigningBatchRepository : ISigningBatchRepository
    {
        private readonly ShDbContext _shDbContext;

        public SigningBatchRepository(ShDbContext shDbContext)
        {
            _shDbContext = shDbContext;
        }

        public Task<SigningBatch?> FindByIdAsync(int id)
        {
            return _shDbContext.SigningBatches.FirstOrDefaultAsync(sb => sb.Id == id);
        }

        public void Add(SigningBatch signingBatch)
        {
            _shDbContext.SigningBatches.Add(signingBatch);
        }

        public void Update(SigningBatch signingBatch)
        {
            _shDbContext.SigningBatches.Update(signingBatch);
        }

        public Task<SigningBatchFile?> FindFileAsync(int signingBatchId, int fileId)
        {
            return _shDbContext.SigningBatchFiles.FirstOrDefaultAsync(sbf => sbf.Id == fileId && sbf.SigningBatchId == signingBatchId);
        }

        // Lô khác của người dùng còn ở trạng thái có thể giữ phiên ký
        public Task<List<int>> GetSessionCapableBatchIdsAsync(string? userId, int exceptBatchId)
        {
            return _shDbContext.SigningBatches
                .Where(sb => sb.CreatedBy == userId && sb.Id != exceptBatchId && SigningBatchConst.SESSION_CAPABLE_STATUSES.Contains(sb.Status))
                .Select(sb => sb.Id)
                .ToListAsync();
        }

        public Task<List<string>> GetFileNamesAsync(int signingBatchId)
        {
            return _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.SigningBatchId == signingBatchId)
                .Select(sbf => sbf.FileName)
                .ToListAsync();
        }

        public async Task<int> GetLastFileOrderAsync(int signingBatchId)
        {
            return await _shDbContext.SigningBatchFiles
                .IgnoreQueryFilters()
                .Where(sbf => sbf.SigningBatchId == signingBatchId)
                .MaxAsync(sbf => (int?)sbf.Order) ?? 0;
        }

        public void AddFiles(List<SigningBatchFile> files)
        {
            _shDbContext.SigningBatchFiles.AddRange(files);
        }

        public Task<List<SigningBatchFile>> GetFailedFilesAsync(int signingBatchId)
        {
            return _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.SigningBatchId == signingBatchId && sbf.Status == SigningBatchFileConst.FAILED)
                .ToListAsync();
        }

        public Task<int> CountPendingFilesAsync(int signingBatchId)
        {
            return _shDbContext.SigningBatchFiles
                .CountAsync(sbf => sbf.SigningBatchId == signingBatchId && sbf.Status == SigningBatchFileConst.PENDING);
        }

        public async Task<List<SigningBatchFile>> ClaimFilesAsync(int signingBatchId, int take, string? modifiedBy, DateTime modifiedDate)
        {
            var files = await _shDbContext.SigningBatchFiles
                .AsNoTracking()
                .Where(sbf => sbf.SigningBatchId == signingBatchId && sbf.Status == SigningBatchFileConst.PENDING)
                .OrderBy(sbf => sbf.Order)
                .Take(take)
                .ToListAsync();
            var ids = files.Select(sbf => sbf.Id).ToList();
            await _shDbContext.SigningBatchFiles
                .Where(sbf => ids.Contains(sbf.Id) && sbf.Status == SigningBatchFileConst.PENDING)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.SIGNING)
                    .SetProperty(sbf => sbf.ModifiedBy, modifiedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, modifiedDate));
            return files;
        }

        public async Task MarkFileSignedAsync(SigningBatchFile file, string signedObjectKey, string signedSha256, string padesLevel, DateTime? ocspProducedAt, DateTime signedAt, DateTime? timestampedAt, string? modifiedBy, DateTime modifiedDate)
        {
            await _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.Id == file.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.DONE)
                    .SetProperty(sbf => sbf.SignedObjectKey, signedObjectKey)
                    .SetProperty(sbf => sbf.SignedSha256, signedSha256)
                    .SetProperty(sbf => sbf.PadesLevel, padesLevel)
                    .SetProperty(sbf => sbf.OcspProducedAt, ocspProducedAt)
                    .SetProperty(sbf => sbf.SignedAt, signedAt)
                    .SetProperty(sbf => sbf.TimestampedAt, timestampedAt)
                    .SetProperty(sbf => sbf.IsSignatureValid, true)
                    .SetProperty(sbf => sbf.SignatureValidationMessage, (string?)null)
                    .SetProperty(sbf => sbf.ErrorMessage, (string?)null)
                    .SetProperty(sbf => sbf.ModifiedBy, modifiedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, modifiedDate));
            await _shDbContext.SigningBatches
                .Where(sb => sb.Id == file.SigningBatchId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sb => sb.SignedFiles, sb => sb.SignedFiles + 1)
                    .SetProperty(sb => sb.ModifiedDate, modifiedDate));
        }

        // Lô còn có thể ký tiếp của dự án (chưa DONE / CANCELLED), mới nhất trước
        public Task<int?> FindUnfinishedProjectBatchIdAsync(int projectId)
        {
            return _shDbContext.SigningBatches
                .AsNoTracking()
                .Where(sb => sb.ProjectId == projectId && SigningBatchConst.UNFINISHED_STATUSES.Contains(sb.Status))
                .OrderByDescending(sb => sb.Id)
                .Select(sb => (int?)sb.Id)
                .FirstOrDefaultAsync();
        }

        public async Task SetFileSourceSha256Async(SigningBatchFile file, string sourceSha256, string? modifiedBy, DateTime modifiedDate)
        {
            await _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.Id == file.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sbf => sbf.SourceSha256, sourceSha256)
                    .SetProperty(sbf => sbf.ModifiedBy, modifiedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, modifiedDate));
        }

        public async Task MarkFileFailedAsync(SigningBatchFile file, string errorMessage, string? modifiedBy, DateTime modifiedDate)
        {
            await _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.Id == file.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.FAILED)
                    .SetProperty(sbf => sbf.ErrorMessage, errorMessage)
                    .SetProperty(sbf => sbf.ModifiedBy, modifiedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, modifiedDate));
            await _shDbContext.SigningBatches
                .Where(sb => sb.Id == file.SigningBatchId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sb => sb.FailedFiles, sb => sb.FailedFiles + 1)
                    .SetProperty(sb => sb.ModifiedDate, modifiedDate));
        }

        public Task ReturnSigningFilesAsync(int signingBatchId, string? modifiedBy, DateTime modifiedDate)
        {
            return _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.SigningBatchId == signingBatchId && sbf.Status == SigningBatchFileConst.SIGNING)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.PENDING)
                    .SetProperty(sbf => sbf.ModifiedBy, modifiedBy)
                    .SetProperty(sbf => sbf.ModifiedDate, modifiedDate));
        }

        public Task<List<SigningBatchFile>> GetSignedFilesAsync(int signingBatchId)
        {
            return _shDbContext.SigningBatchFiles
                .AsNoTracking()
                .Where(sbf => sbf.SigningBatchId == signingBatchId && sbf.Status == SigningBatchFileConst.DONE && sbf.SignedObjectKey != null)
                .OrderBy(sbf => sbf.Order)
                .ToListAsync();
        }

        // Lô còn trạng thái mới mà lần thao tác cuối (hoặc lúc tạo) đã quá hạn bỏ dở
        public Task<List<SigningBatch>> GetAbandonedNewBatchesAsync(DateTime modifiedBefore)
        {
            return _shDbContext.SigningBatches
                .Where(sb => sb.Status == SigningBatchConst.NEW && (sb.ModifiedDate ?? sb.CreatedDate) < modifiedBefore)
                .ToListAsync();
        }

        public Task DeleteFilesAsync(int signingBatchId, string? deletedBy, DateTime deletedDate)
        {
            return _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.SigningBatchId == signingBatchId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sbf => sbf.Deleted, true)
                    .SetProperty(sbf => sbf.DeletedBy, deletedBy)
                    .SetProperty(sbf => sbf.DeletedDate, deletedDate));
        }

        public async Task PauseInterruptedAsync(string stopReason, DateTime modifiedDate)
        {
            await _shDbContext.SigningBatchFiles
                .Where(sbf => sbf.Status == SigningBatchFileConst.SIGNING)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sbf => sbf.Status, SigningBatchFileConst.PENDING)
                    .SetProperty(sbf => sbf.ModifiedDate, modifiedDate));
            await _shDbContext.SigningBatches
                .Where(sb => sb.Status == SigningBatchConst.SIGNING)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(sb => sb.Status, SigningBatchConst.PAUSED)
                    .SetProperty(sb => sb.StopReason, stopReason)
                    .SetProperty(sb => sb.ModifiedDate, modifiedDate));
        }
    }
}
