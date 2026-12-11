using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Dtos.SignalR;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Base.Interfaces.External.SignalR;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.SignalR;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Core.Implements
{
    public class SignalRService : BaseService, ISignalRService
    {
        private readonly ISignalRExternal _signalRExternal;

        public SignalRService(KhoDbContext khoDbContext, IMapper mapper, ILogger<SignalRService> logger, IRequestContext requestContext, TimeProvider timeProvider,
            ISignalRExternal signalRExternal)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _signalRExternal = signalRExternal;
        }

        // Hub có đang nhận kết nối không và số kết nối hiện có
        public SignalRConnectionDto CheckConnection()
        {
            _logger.LogInformation($"{nameof(CheckConnection)}");
            return _signalRExternal.CheckConnection();
        }

        // Gửi sự kiện Ping tới mọi kết nối của chính mình để FE kiểm đường realtime
        public async Task<SignalRPingDto> Ping()
        {
            _logger.LogInformation($"{nameof(Ping)}");
            var currentUserId = getCurrentUserId();
            await _signalRExternal.SendToUserAsync(currentUserId, SignalRConst.EVENT_PING, new SignalRPingMessageDto
            {
                Message = SignalRConst.PING_MESSAGE,
                SentDate = GetVietnamTime(),
            });
            return new SignalRPingDto
            {
                UserId = currentUserId,
                ConnectionCount = _signalRExternal.CountUserConnections(currentUserId),
            };
        }
    }
}
