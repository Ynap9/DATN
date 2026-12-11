using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.Health;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.Health;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Core.Implements
{
    public class SystemHealthService : BaseService, ISystemHealthService
    {
        private readonly ISystemHealthExternal _systemHealthExternal;

        public SystemHealthService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SystemHealthService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISystemHealthExternal systemHealthExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _systemHealthExternal = systemHealthExternal;
        }

        // Tình trạng DB, kho file, tác vụ nền; không ghi log mỗi lượt vì công cụ giám sát gọi định kỳ
        public Task<SystemHealthDto> Check()
        {
            return _systemHealthExternal.CheckAsync();
        }
    }
}
