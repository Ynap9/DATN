using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.BackgroundJob;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.BackgroundJob;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Core.Implements
{
    public class BackgroundJobService : BaseService, IBackgroundJobService
    {
        private readonly IBackgroundJobExternal _backgroundJobExternal;

        public BackgroundJobService(KhoDbContext khoDbContext, IMapper mapper, ILogger<BackgroundJobService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IBackgroundJobExternal backgroundJobExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _backgroundJobExternal = backgroundJobExternal;
        }

        // Hangfire có kết nối được và số server đang chạy
        public BackgroundJobConnectionDto CheckConnection()
        {
            _logger.LogInformation($"{nameof(CheckConnection)}");
            return _backgroundJobExternal.CheckConnection();
        }
    }
}
