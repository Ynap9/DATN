using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.applications.Module.Packaging.Implements;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Packaging.Jobs
{
    public class PackageSessionCleanupJob : BaseService
    {
        private readonly IFileStorageExternal _fileStorageExternal;

        public PackageSessionCleanupJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<PackageSessionCleanupJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IFileStorageExternal fileStorageExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _fileStorageExternal = fileStorageExternal;
        }

        // Phiên quá hạn giữ: dọn file trên kho file rồi xoá mềm phiên cùng gói và file của phiên
        public async Task ExecuteAsync()
        {
            var now = GetVietnamTime();
            _logger.LogInformation($"{nameof(ExecuteAsync)} now={now:yyyyMMddHHmm}");
            foreach (var session in _khoDbContext.PackageSessions.Where(ps => ps.ExpiredDate < now).ToList())
            {
                await _fileStorageExternal.DeleteByPrefixAsync(PackageSessionService.BuildSessionObjectKeyPrefix(session.Id));
                foreach (var dossier in _khoDbContext.PackageDossiers.Where(pd => pd.SessionId == session.Id).ToList())
                {
                    dossier.Deleted = true;
                    dossier.DeletedBy = AuditLogConstants.SYSTEM_USER;
                    dossier.DeletedDate = now;
                }
                foreach (var document in _khoDbContext.PackageDocuments.Where(pd => pd.SessionId == session.Id).ToList())
                {
                    document.Deleted = true;
                    document.DeletedBy = AuditLogConstants.SYSTEM_USER;
                    document.DeletedDate = now;
                }
                session.Deleted = true;
                session.DeletedBy = AuditLogConstants.SYSTEM_USER;
                session.DeletedDate = now;
                _khoDbContext.SaveChanges();
            }
        }
    }
}
