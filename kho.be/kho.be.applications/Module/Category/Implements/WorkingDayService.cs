using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Category.Dtos.Holiday;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using Microsoft.Extensions.Logging;

namespace kho.be.applications.Module.Category.Implements
{
    // Ngày làm việc = trừ Thứ Bảy, Chủ nhật và ngày Lễ / Nghỉ bù, cộng lại ngày Làm bù; lịch Dự kiến cũng tính như đã xác nhận
    public class WorkingDayService : BaseService, IWorkingDayService
    {
        public WorkingDayService(KhoDbContext khoDbContext, IMapper mapper, ILogger<WorkingDayService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Ngày có phải ngày làm việc
        public bool IsWorkingDay(DateTime date)
        {
            return IsWorkingDay(date.Date, []);
        }

        // Ngày làm việc thứ n tính sau ngày date (không tính chính ngày date); n = 0 trả lại date
        public DateTime AddWorkingDays(DateTime date, int days)
        {
            if (days < 0)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            }
            var calendars = new Dictionary<int, WorkingDayYearCalendarDto>();
            var result = date.Date;
            var counted = 0;
            while (counted < days)
            {
                result = result.AddDays(1);
                if (IsWorkingDay(result, calendars))
                {
                    counted++;
                }
            }
            return result;
        }

        // Số ngày làm việc từ fromDate đến toDate, tính cả hai đầu
        public int CountWorkingDays(DateTime fromDate, DateTime toDate)
        {
            if (fromDate.Date > toDate.Date)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayDateRange);
            }
            var calendars = new Dictionary<int, WorkingDayYearCalendarDto>();
            var count = 0;
            for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
            {
                if (IsWorkingDay(date, calendars))
                {
                    count++;
                }
            }
            return count;
        }

        // Nạp lịch từng năm một lần cho mỗi lượt tính để vòng lặp theo ngày không truy vấn lại
        private bool IsWorkingDay(DateTime date, Dictionary<int, WorkingDayYearCalendarDto> calendars)
        {
            if (!calendars.TryGetValue(date.Year, out var calendar))
            {
                calendar = LoadYearCalendar(date.Year);
                calendars[date.Year] = calendar;
            }
            if (HolidayService.IsWeekend(date))
            {
                return calendar.WorkDates.Contains(date);
            }
            return !calendar.OffDates.Contains(date);
        }

        private WorkingDayYearCalendarDto LoadYearCalendar(int year)
        {
            if (!_khoDbContext.HolidayYears.Any(y => y.Year == year))
            {
                _logger.LogWarning($"{nameof(LoadYearCalendar)} year={year}: năm chưa có lịch nghỉ, chỉ trừ Thứ Bảy / Chủ nhật");
            }
            var yearStart = new DateTime(year, 1, 1);
            var yearEnd = yearStart.AddYears(1).AddDays(-1);
            // Lấy theo khoảng ngày chứ không theo cột Year: khối nghỉ cuối năm có thể kéo sang đầu năm sau
            var holidays = _khoDbContext.Holidays
                .Where(h => h.FromDate <= yearEnd && h.ToDate >= yearStart)
                .Select(h => new { h.FromDate, h.ToDate, h.Kind })
                .ToList();
            var offDates = new HashSet<DateTime>();
            var workDates = new HashSet<DateTime>();
            foreach (var holiday in holidays)
            {
                var dates = holiday.Kind == HolidayConst.KIND_COMPENSATORY_WORK ? workDates : offDates;
                for (var date = holiday.FromDate.Date; date <= holiday.ToDate.Date; date = date.AddDays(1))
                {
                    dates.Add(date);
                }
            }
            return new WorkingDayYearCalendarDto(offDates, workDates);
        }
    }
}
