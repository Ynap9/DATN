using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.DigitalSignature.Implements;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.DigitalSignature;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.DigitalSignature.Jobs
{
    public class SigningBatchCleanupJob : BaseService
    {
        private readonly IFileStorageExternal _fileStorageExternal;

        public SigningBatchCleanupJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<SigningBatchCleanupJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
        }

        // Lô mới tạo mà bỏ dở quá số ngày quy định: xoá mềm lô cùng file rồi dọn file đã tải lên kho file (không đụng lô đang ký)
        public async Task ExecuteAsync()
        {
            var now = GetVietnamTime();
            var modifiedBefore = now.AddDays(-SigningBatchConst.ABANDONED_DAYS);
            var batches = _khoDbContext.SigningBatches
                .Where(sb => sb.Status == SigningBatchConst.NEW && (sb.ModifiedDate ?? sb.CreatedDate) < modifiedBefore)
                .ToList();
            _logger.LogInformation($"{nameof(ExecuteAsync)} now={now:yyyyMMddHHmm}, batchCount={batches.Count}");
            foreach (var batch in batches)
            {
                batch.Deleted = true;
                batch.DeletedBy = AuditLogConstants.SYSTEM_USER;
                batch.DeletedDate = now;
                foreach (var file in _khoDbContext.SigningBatchFiles.Where(sbf => sbf.SigningBatchId == batch.Id).ToList())
                {
                    file.Deleted = true;
                    file.DeletedBy = AuditLogConstants.SYSTEM_USER;
                    file.DeletedDate = now;
                }
                _khoDbContext.SaveChanges();
                await _fileStorageExternal.DeleteByPrefixAsync(SigningBatchService.BuildBatchObjectKeyPrefix(batch.Id));
            }
        }
    }
}
