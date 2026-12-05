using AutoMapper;
using Microsoft.Extensions.Logging;
using sh.be.applications.Base;
using sh.be.applications.Base.Dtos.Health;
using sh.be.applications.Base.Interfaces.Api;
using sh.be.applications.Base.Interfaces.External.Health;
using sh.be.applications.Module.Core.Interfaces.Services;
using sh.be.domain.Base;
using sh.be.domain.Module.Core.Repositories;

namespace sh.be.applications.Module.Core.Implements
{
    public class SystemHealthService : BaseService, ISystemHealthService
    {
        private readonly ISystemHealthExternal _systemHealthExternal;

        public SystemHealthService(IUnitOfWork unitOfWork, IAuditLogRepository auditLogRepository, IMapper mapper, ILogger<SystemHealthService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISystemHealthExternal systemHealthExternal
        ) : base(unitOfWork, auditLogRepository, mapper, logger, requestContext, timeProvider)
        {
            _systemHealthExternal = systemHealthExternal;
        }

        // Tình trạng DB, Redis, kho file, tác vụ nền; không ghi log mỗi lượt vì công cụ giám sát gọi định kỳ
        public async Task<SystemHealthDto> Check()
        {
            return await _systemHealthExternal.CheckAsync();
        }
    }
}
