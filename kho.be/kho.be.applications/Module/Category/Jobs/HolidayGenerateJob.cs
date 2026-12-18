using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Category.Implements;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.applications.Module.Core.Dtos.Notification;
using kho.be.applications.Module.Core.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Category.Jobs
{
    public class HolidayGenerateJob : BaseService
    {
        private readonly IHolidayService _holidayService;
        private readonly INotificationService _notificationService;

        public HolidayGenerateJob(KhoDbContext khoDbContext, IMapper mapper, ILogger<HolidayGenerateJob> logger, IRequestContext requestContext, TimeProvider timeProvider,
            IHolidayService holidayService, INotificationService notificationService)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
            _holidayService = holidayService;
            _notificationService = notificationService;
        }

        // Chạy hằng ngày: đã tới ngày chạy cài đặt mà năm sau chưa có lịch thì sinh lịch Dự kiến rồi báo vai trò cài đặt;
        // chạy mỗi ngày để đổi ngày chạy trên màn có hiệu lực ngay và lỡ một ngày thì lần sau vẫn bù
        public async Task ExecuteAsync()
        {
            var now = GetVietnamTime();
            var nextYear = now.Year + 1;
            var settings = _holidayService.FindSettings();
            if (!HolidayService.TryParseRunDate(settings.RunDate, out var day, out var month))
            {
                _logger.LogWarning($"{nameof(ExecuteAsync)} runDate={settings.RunDate}: ngày chạy sai dạng, bỏ qua");
                return;
            }
            var runDate = new DateTime(now.Year, month, Math.Min(day, DateTime.DaysInMonth(now.Year, month)));
            var hasNextYear = _khoDbContext.HolidayYears.Any(y => y.Year == nextYear);
            _logger.LogInformation($"{nameof(ExecuteAsync)} now={now:yyyyMMddHHmm}, runDate={runDate:yyyyMMdd}, nextYear={nextYear}, hasNextYear={hasNextYear}");
            if (now.Date < runDate || hasNextYear)
            {
                return;
            }
            _holidayService.Generate(nextYear);
            var userIds = (from ur in _khoDbContext.UserRoles
                           join r in _khoDbContext.Roles on ur.RoleId equals r.Id
                           where r.Name == settings.NotifyRoleName
                           select ur.UserId).Distinct().ToList();
            await _notificationService.NotifyAsync(new NotifyRequestDto
            {
                Type = NotificationConst.TYPE_HOLIDAY_GENERATED,
                RefType = HolidayConst.NOTIFY_REF_TYPE,
                RefId = nextYear.ToString(),
                UserIds = userIds,
                SubjectName = String.Format(HolidayConst.NOTIFY_SUBJECT_FORMAT, nextYear, HolidayConst.YEAR_STATUS_NAMES[HolidayConst.YEAR_DRAFT]),
            });
        }
    }
}
