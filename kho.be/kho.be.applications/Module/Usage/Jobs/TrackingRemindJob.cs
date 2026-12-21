using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Usage.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Usage.Jobs
{
    public class TrackingRemindJob : BaseService
    {
        private readonly ITrackingService _trackingService;

        public TrackingRemindJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<TrackingRemindJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ITrackingService trackingService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _trackingService = trackingService;
        }

        // Mỗi sáng (NĐ 113 Đ19.1): nhắc việc hết hạn hôm nay và việc quá hạn; ngày nghỉ thì service tự bỏ qua
        public Task ExecuteAsync()
        {
            return _trackingService.RemindDue();
        }
    }
}
