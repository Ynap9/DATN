using AutoMapper;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Base
{
    // Service truy vấn thẳng KhoDbContext;
    public class BaseService
    {
        public static readonly TimeZoneInfo VietnamTimeZone = DateTimeUtils.VietnamTimeZone;
        public readonly KhoDbContext _khoDbContext;
        public readonly IMapper _mapper;
        public readonly ILogger<BaseService> _logger;
        public readonly IRequestContext _requestContext;
        public readonly TimeProvider _timeProvider;

        public BaseService(KhoDbContext khoDbContext, IMapper mapper, ILogger<BaseService> logger, IRequestContext requestContext, TimeProvider timeProvider)
        {
            _khoDbContext = khoDbContext;
            _mapper = mapper;
            _logger = logger;
            _requestContext = requestContext;
            _timeProvider = timeProvider;
        }

        protected string getCurrentUserId()
        {
            return _requestContext.UserId!;
        }

        protected DateTime GetVietnamTime()
        {
            return TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), VietnamTimeZone).DateTime;
        }

        // Chỉ thêm vào DbContext, ghi xuống cùng SaveChanges của thao tác chính
        protected void AddAuditLog(string action, string actionType, string content, object? oldData = null, object? newData = null, string? userId = null)
        {
            _khoDbContext.AuditLogs.Add(new AuditLog
            {
                UserId = userId ?? _requestContext.UserId,
                Action = action,
                ActionType = actionType,
                Content = content,
                OldData = AuditLogUtils.ToJson(oldData),
                NewData = AuditLogUtils.ToJson(newData),
                Source = _requestContext.Source ?? AuditLogConstants.SOURCE_SYSTEM,
                ContentType = _requestContext.ContentType,
                CreatedDate = GetVietnamTime(),
            });
        }
    }
}
