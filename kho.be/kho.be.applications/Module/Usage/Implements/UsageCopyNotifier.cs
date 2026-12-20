using kho.be.applications.Base.Interfaces.External.Mail;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.domain.Module.Usage.Entities;
using kho.be.shared.Constants.Core;
using kho.be.shared.Constants.Usage;
using kho.be.shared.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace kho.be.applications.Module.Usage.Implements
{
    // Báo độc giả có bản cấp sẵn sàng: chuông, và thư kèm link trang Phiếu của tôi khi phiếu chọn nhận qua thư điện tử (TT05 Đ40.5).
    // Thư không đính tệp và link không tải thẳng được, độc giả phải đăng nhập
    public class UsageCopyNotifier
    {
        private readonly INotificationService _notificationService;
        private readonly IMailExternal _mailExternal;
        private readonly AuthServerSettings _authServerSettings;
        private readonly ILogger<UsageCopyNotifier> _logger;

        public UsageCopyNotifier(INotificationService notificationService, IMailExternal mailExternal, IOptions<AuthServerSettings> authServerSettings,
            ILogger<UsageCopyNotifier> logger)
        {
            _notificationService = notificationService;
            _mailExternal = mailExternal;
            _authServerSettings = authServerSettings.Value;
            _logger = logger;
        }

        public async Task NotifyReadyAsync(UsageRequest request, string? readerEmail, IReadOnlyCollection<UsageCopy> copies, string? actorUserId)
        {
            if (copies.Count == 0)
            {
                return;
            }
            var kinds = String.Join(UsageRequestConst.ERROR_SEPARATOR, copies.Select(c => UsageCopyConst.KIND_NAMES[c.Kind]).Distinct());
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_USAGE_COPY_READY,
                RefType = UsageRequestConst.REF_TYPE_USAGE_REQUEST,
                RefId = request.Id.ToString(CultureInfo.InvariantCulture),
                UserIds = [request.ReaderUserId],
                ActorUserId = actorUserId,
                ExcludeActor = true,
                SubjectName = request.Code,
                ErrorMessage = kinds,
            });
            if (request.DeliveryMethod != UsageRequestConst.DELIVERY_EMAIL || String.IsNullOrWhiteSpace(readerEmail))
            {
                return;
            }
            var link = String.Format(CultureInfo.InvariantCulture, UsageCopyConst.MY_REQUEST_PATH_FORMAT, _authServerSettings.AppUrl.TrimEnd('/'), request.Id);
            var until = copies.Min(c => c.DownloadUntil)?.ToString(UsageCopyConst.AUTH_DATE_FORMAT, CultureInfo.InvariantCulture) ?? String.Empty;
            try
            {
                await _mailExternal.SendAsync(readerEmail, String.Format(UsageCopyConst.MAIL_SUBJECT_FORMAT, request.Code),
                    String.Format(UsageCopyConst.MAIL_BODY_FORMAT, request.Code, link, until));
            }
            catch (Exception ex)
            {
                // Bản đã sẵn sàng và có chuông; thư lỗi không làm hỏng việc cấp
                _logger.LogError(ex, $"{nameof(NotifyReadyAsync)} requestId={request.Id}");
            }
        }
    }
}
