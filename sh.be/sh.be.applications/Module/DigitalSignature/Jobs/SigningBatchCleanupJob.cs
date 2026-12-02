using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.domain.Base;
using sh.be.domain.Module.Core.Repositories;
using sh.be.domain.Module.DigitalSignature.Repositories;
using sh.be.domain.Module.DigitalSignature.Services;
using sh.be.shared.Constants.DigitalSignature;

namespace sh.be.applications.Module.DigitalSignature.Jobs
{
    public class SigningBatchCleanupJob : BaseService
    {
        private readonly ISigningBatchRepository _signingBatchRepository;
        private readonly IFileStorageExternal _fileStorageExternal;

        public SigningBatchCleanupJob(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<SigningBatchCleanupJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISigningBatchRepository signingBatchRepository, IFileStorageExternal fileStorageExternal
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _signingBatchRepository = signingBatchRepository;
            _fileStorageExternal = fileStorageExternal;
        }

        // Lô mới tạo mà bỏ dở quá số ngày quy định: xóa mềm rồi dọn file đã tải lên kho (không đụng lô đang ký)
        public async Task ExecuteAsync()
        {
            var now = GetVietnamTime();
            var batches = await _signingBatchRepository.GetAbandonedNewBatchesAsync(now.AddDays(-SigningBatchConst.ABANDONED_DAYS));
            _logger.LogInformation($"{nameof(ExecuteAsync)}, now={now:yyyyMMddHHmm}, batchCount={batches.Count}");
            foreach (var batch in batches)
            {
                batch.Delete(null, now);
                _signingBatchRepository.Update(batch);
                await _signingBatchRepository.DeleteFilesAsync(batch.Id, null, now);
                await _unitOfWork.SaveChangesAsync();
                await _fileStorageExternal.DeleteByPrefixAsync(SigningBatchDomainService.BuildBatchObjectKeyPrefix(batch.Id));
            }
        }
    }
}
