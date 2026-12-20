using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Usage.Jobs
{
    public class UsageCopyPurgeJob : BaseService
    {
        private readonly IUsageCopyService _usageCopyService;

        public UsageCopyPurgeJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<UsageCopyPurgeJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IUsageCopyService usageCopyService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _usageCopyService = usageCopyService;
        }

        // Hằng ngày: bản đọc / bản sao / DIP quá hạn thì Hết hạn, tới ngày xoá thì xoá tệp (TT05 Đ37.5, 40.5)
        public Task ExecuteAsync()
        {
            return _usageCopyService.PurgeExpired();
        }
    }
}
