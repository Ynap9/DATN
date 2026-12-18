using AutoMapper;
using kho.be.applications.Base;
using kho.be.applications.Base.Interfaces.Api;
using kho.be.applications.Module.Category.Dtos.Holiday;
using kho.be.applications.Module.Category.Interfaces;
using kho.be.domain.Module.Category.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Utils;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace kho.be.applications.Module.Category.Implements
{
    public class HolidayService : BaseService, IHolidayService
    {
        public HolidayService(KhoDbContext khoDbContext, IMapper mapper, ILogger<HolidayService> logger, IRequestContext requestContext, TimeProvider timeProvider)
            : base(khoDbContext, mapper, logger, requestContext, timeProvider)
        {
        }

        // Trạng thái lịch nghỉ của năm và các dòng theo ngày; năm chưa sinh thì Status null, không có dòng
        public ViewHolidayYearDto FindYear(int year)
        {
            _logger.LogInformation($"{nameof(FindYear)} year={year}");
            var holidayYear = _khoDbContext.HolidayYears.FirstOrDefault(y => y.Year == year);
            var items = _khoDbContext.Holidays
                .Where(h => h.Year == year)
                .OrderBy(h => h.FromDate).ThenBy(h => h.Id)
                .ToList()
                .Select(h => new ViewHolidayDto
                {
                    Id = h.Id,
                    FromDate = h.FromDate,
                    ToDate = h.ToDate,
                    DayCount = (h.ToDate - h.FromDate).Days + 1,
                    Name = h.Name,
                    Kind = h.Kind,
                    Source = h.Source,
                    HolidayRuleId = h.HolidayRuleId,
                })
                .ToList();
            return new ViewHolidayYearDto
            {
                Year = year,
                Status = holidayYear?.Status,
                GeneratedDate = holidayYear?.GeneratedDate,
                ConfirmedByName = holidayYear?.ConfirmedBy == null ? null
                    : _khoDbContext.Users.Where(u => u.Id == holidayYear.ConfirmedBy).Select(u => u.FullName).FirstOrDefault(),
                ConfirmedDate = holidayYear?.ConfirmedDate,
                Items = items,
            };
        }

        // Sinh (lại) lịch Dự kiến của năm từ quy tắc ngày lễ: bỏ dòng Tự sinh cũ, giữ dòng Sửa tay / Thêm tay, rồi thêm Lễ và Nghỉ bù
        public void Generate(int year)
        {
            _logger.LogInformation($"{nameof(Generate)} year={year}");
            if (year < HolidayConst.MIN_YEAR || year > HolidayConst.MAX_YEAR)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            }
            var holidayYear = _khoDbContext.HolidayYears.FirstOrDefault(y => y.Year == year);
            if (holidayYear?.Status == HolidayConst.YEAR_CONFIRMED)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayYearConfirmed);
            }
            // Job chạy không có người đăng nhập nên ghi người làm là hệ thống
            var userId = _requestContext.UserId ?? AuditLogConstants.SYSTEM_USER;
            var now = GetVietnamTime();
            var rows = _khoDbContext.Holidays.Where(h => h.Year == year).ToList();
            foreach (var row in rows.Where(h => h.Source == HolidayConst.SOURCE_AUTO))
            {
                row.Deleted = true;
                row.DeletedBy = userId;
                row.DeletedDate = now;
            }
            var keptRows = rows.Where(h => h.Source != HolidayConst.SOURCE_AUTO).ToList();
            var compensatoryEnabled = FindSettings().CompensatoryEnabled;

            // Quy tắc đã có dòng Lễ / Nghỉ bù bị sửa tay thì giữ dòng sửa, không sinh chồng thêm
            var editedHolidayRuleIds = keptRows.Where(h => h.Kind == HolidayConst.KIND_HOLIDAY && h.HolidayRuleId != null)
                .Select(h => h.HolidayRuleId!.Value).ToHashSet();
            var editedCompensatoryRuleIds = keptRows.Where(h => h.Kind == HolidayConst.KIND_COMPENSATORY_OFF && h.HolidayRuleId != null)
                .Select(h => h.HolidayRuleId!.Value).ToHashSet();
            var rules = _khoDbContext.HolidayRules
                .Where(r => r.IsActive && r.FromYear <= year)
                .OrderBy(r => r.Id)
                .ToList();
            var newHolidays = new List<Holiday>();
            foreach (var rule in rules.Where(r => !editedHolidayRuleIds.Contains(r.Id)))
            {
                var fromDate = FindRuleStartDate(rule, year);
                if (fromDate == null)
                {
                    _logger.LogWarning($"{nameof(Generate)} year={year} ruleId={rule.Id}: ngày bắt đầu không có trong năm, bỏ qua");
                    continue;
                }
                newHolidays.Add(new Holiday
                {
                    Year = year,
                    FromDate = fromDate.Value,
                    ToDate = fromDate.Value.AddDays(rule.DayCount - 1),
                    Name = rule.Name,
                    Kind = HolidayConst.KIND_HOLIDAY,
                    Source = HolidayConst.SOURCE_AUTO,
                    HolidayRuleId = rule.Id,
                    CreatedBy = userId,
                    CreatedDate = now,
                });
            }

            // Nghỉ bù chỉ tính từ dòng Lễ vừa sinh: dòng Lễ sửa tay (vd. Tết theo thông báo) đã gộp sẵn ngày bù
            if (compensatoryEnabled)
            {
                var offDates = keptRows.Concat(newHolidays)
                    .Where(h => h.Kind != HolidayConst.KIND_COMPENSATORY_WORK)
                    .SelectMany(h => EachDate(h.FromDate, h.ToDate))
                    .ToHashSet();
                var workDates = keptRows.Where(h => h.Kind == HolidayConst.KIND_COMPENSATORY_WORK)
                    .SelectMany(h => EachDate(h.FromDate, h.ToDate))
                    .ToHashSet();
                var compensatedDates = new HashSet<DateTime>();
                foreach (var holiday in newHolidays.OrderBy(h => h.FromDate).ToList())
                {
                    if (editedCompensatoryRuleIds.Contains(holiday.HolidayRuleId!.Value))
                    {
                        continue;
                    }
                    foreach (var date in EachDate(holiday.FromDate, holiday.ToDate).Where(d => IsWeekend(d) && !workDates.Contains(d)))
                    {
                        if (!compensatedDates.Add(date))
                        {
                            continue;
                        }
                        // Ngày làm việc kế tiếp sau cả khối nghỉ (cuối tuần, lễ liền kề và ngày bù đã xếp)
                        var compensatoryDate = date.AddDays(1);
                        while (offDates.Contains(compensatoryDate) || (IsWeekend(compensatoryDate) && !workDates.Contains(compensatoryDate)))
                        {
                            compensatoryDate = compensatoryDate.AddDays(1);
                        }
                        offDates.Add(compensatoryDate);
                        newHolidays.Add(new Holiday
                        {
                            Year = year,
                            FromDate = compensatoryDate,
                            ToDate = compensatoryDate,
                            Name = String.Format(HolidayConst.COMPENSATORY_OFF_NAME_FORMAT, date,
                                date.DayOfWeek == DayOfWeek.Saturday ? HolidayConst.SATURDAY_NAME : HolidayConst.SUNDAY_NAME),
                            Kind = HolidayConst.KIND_COMPENSATORY_OFF,
                            Source = HolidayConst.SOURCE_AUTO,
                            HolidayRuleId = holiday.HolidayRuleId,
                            CreatedBy = userId,
                            CreatedDate = now,
                        });
                    }
                }
            }

            _khoDbContext.Holidays.AddRange(newHolidays);
            if (holidayYear == null)
            {
                _khoDbContext.HolidayYears.Add(new HolidayYear
                {
                    Year = year,
                    Status = HolidayConst.YEAR_DRAFT,
                    GeneratedDate = now,
                    CreatedBy = userId,
                    CreatedDate = now,
                });
            }
            else
            {
                holidayYear.GeneratedDate = now;
                holidayYear.ModifiedBy = userId;
                holidayYear.ModifiedDate = now;
            }
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_GENERATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(HolidayConst.AUDIT_GENERATE_FORMAT, year, newHolidays.Count, keptRows.Count), userId: userId);
            _khoDbContext.SaveChanges();
        }

        // Xác nhận lịch đã đối chiếu thông báo của Bộ Nội vụ; sau đó vẫn thêm / sửa dòng được nhưng không sinh lại
        public void Confirm(int year)
        {
            _logger.LogInformation($"{nameof(Confirm)} year={year}");
            var holidayYear = _khoDbContext.HolidayYears.FirstOrDefault(y => y.Year == year)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayYearNotFound);
            if (holidayYear.Status == HolidayConst.YEAR_CONFIRMED)
            {
                return;
            }
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            holidayYear.Status = HolidayConst.YEAR_CONFIRMED;
            holidayYear.ConfirmedBy = currentUserId;
            holidayYear.ConfirmedDate = now;
            holidayYear.ModifiedBy = currentUserId;
            holidayYear.ModifiedDate = now;
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_CONFIRM, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(HolidayConst.AUDIT_CONFIRM_FORMAT, year));
            _khoDbContext.SaveChanges();
        }

        // Thêm tay một dòng Lễ / Nghỉ bù / Làm bù vào năm đã có lịch
        public void CreateHoliday(CreateHolidayDto dto)
        {
            _logger.LogInformation($"{nameof(CreateHoliday)} dto={JsonSerializer.Serialize(dto)}");
            if (!_khoDbContext.HolidayYears.Any(y => y.Year == dto.Year))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayYearNotFound);
            }
            var holiday = new Holiday { Year = dto.Year, Source = HolidayConst.SOURCE_MANUAL };
            ApplyHolidayInfo(holiday, dto.FromDate, dto.ToDate, dto.Name, dto.Kind);
            _khoDbContext.Holidays.Add(holiday);
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE,
                String.Format(HolidayConst.AUDIT_CREATE_FORMAT, holiday.Name, holiday.FromDate, holiday.ToDate), null,
                new { holiday.Year, holiday.FromDate, holiday.ToDate, holiday.Name, holiday.Kind });
            _khoDbContext.SaveChanges();
        }

        // Sửa một dòng; dòng Tự sinh bị sửa thành Sửa tay để lần sinh lại giữ nguyên
        public void UpdateHoliday(int id, UpdateHolidayDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateHoliday)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var holiday = _khoDbContext.Holidays.FirstOrDefault(h => h.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayNotFound);
            var oldData = new { holiday.FromDate, holiday.ToDate, holiday.Name, holiday.Kind, holiday.Source };
            ApplyHolidayInfo(holiday, dto.FromDate, dto.ToDate, dto.Name, dto.Kind);
            if (holiday.Source == HolidayConst.SOURCE_AUTO)
            {
                holiday.Source = HolidayConst.SOURCE_EDITED;
            }
            holiday.ModifiedBy = getCurrentUserId();
            holiday.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE,
                String.Format(HolidayConst.AUDIT_UPDATE_FORMAT, holiday.Name, holiday.Year), oldData,
                new { holiday.FromDate, holiday.ToDate, holiday.Name, holiday.Kind, holiday.Source });
            _khoDbContext.SaveChanges();
        }

        // Xoá mềm một dòng
        public void DeleteHoliday(int id)
        {
            _logger.LogInformation($"{nameof(DeleteHoliday)} id={id}");
            var holiday = _khoDbContext.Holidays.FirstOrDefault(h => h.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayNotFound);
            holiday.Deleted = true;
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_UPDATE, AuditLogConstants.ACTION_TYPE_DELETE,
                String.Format(HolidayConst.AUDIT_DELETE_FORMAT, holiday.Name, holiday.FromDate, holiday.ToDate),
                new { holiday.Year, holiday.FromDate, holiday.ToDate, holiday.Name, holiday.Kind, holiday.Source });
            _khoDbContext.SaveChanges();
        }

        // Quy tắc ngày lễ theo thứ tự thêm
        public List<ViewHolidayRuleDto> FindRules()
        {
            _logger.LogInformation($"{nameof(FindRules)}");
            return _khoDbContext.HolidayRules
                .OrderBy(r => r.Id)
                .Select(r => new ViewHolidayRuleDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    CalendarType = r.CalendarType,
                    Day = r.Day,
                    Month = r.Month,
                    DayCount = r.DayCount,
                    FromYear = r.FromYear,
                    Note = r.Note,
                    IsActive = r.IsActive,
                })
                .ToList();
        }

        // Thêm quy tắc ngày lễ; áp dụng từ lần sinh lịch sau
        public void CreateRule(CreateHolidayRuleDto dto)
        {
            _logger.LogInformation($"{nameof(CreateRule)} dto={JsonSerializer.Serialize(dto)}");
            var rule = new HolidayRule();
            ApplyRuleInfo(rule, dto.Name, dto.CalendarType, dto.Day, dto.Month, dto.DayCount, dto.FromYear, dto.Note, dto.IsActive);
            _khoDbContext.HolidayRules.Add(rule);
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_RULE_UPDATE, AuditLogConstants.ACTION_TYPE_CREATE, String.Format(HolidayConst.AUDIT_RULE_CREATE_FORMAT, rule.Name), null,
                new { rule.Name, rule.CalendarType, rule.Day, rule.Month, rule.DayCount, rule.FromYear, rule.Note, rule.IsActive });
            _khoDbContext.SaveChanges();
        }

        // Sửa / tắt quy tắc ngày lễ; lịch đã sinh không đổi theo, Sinh lại năm Dự kiến mới áp
        public void UpdateRule(int id, UpdateHolidayRuleDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateRule)} id={id} dto={JsonSerializer.Serialize(dto)}");
            var rule = _khoDbContext.HolidayRules.FirstOrDefault(r => r.Id == id)
                ?? throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleNotFound);
            var oldData = new { rule.Name, rule.CalendarType, rule.Day, rule.Month, rule.DayCount, rule.FromYear, rule.Note, rule.IsActive };
            ApplyRuleInfo(rule, dto.Name, dto.CalendarType, dto.Day, dto.Month, dto.DayCount, dto.FromYear, dto.Note, dto.IsActive);
            rule.ModifiedBy = getCurrentUserId();
            rule.ModifiedDate = GetVietnamTime();
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_RULE_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, String.Format(HolidayConst.AUDIT_RULE_UPDATE_FORMAT, rule.Name), oldData,
                new { rule.Name, rule.CalendarType, rule.Day, rule.Month, rule.DayCount, rule.FromYear, rule.Note, rule.IsActive });
            _khoDbContext.SaveChanges();
        }

        // Thẻ Sinh lịch tự động: ngày chạy, bật nghỉ bù, vai trò nhận thông báo (dòng nhóm HOLIDAY của BusinessRule)
        public ViewHolidaySettingDto FindSettings()
        {
            var settings = FindSettingRows();
            return new ViewHolidaySettingDto
            {
                RunDate = settings[BusinessRuleConst.CODE_HOLIDAY_RUN_DATE].TextValue ?? BusinessRuleConst.DEFAULT_HOLIDAY_RUN_DATE,
                CompensatoryEnabled = bool.TryParse(settings[BusinessRuleConst.CODE_HOLIDAY_COMPENSATORY_ENABLED].TextValue, out var enabled) && enabled,
                NotifyRoleName = settings[BusinessRuleConst.CODE_HOLIDAY_NOTIFY_ROLE].TextValue ?? String.Empty,
            };
        }

        // Lưu thẻ Sinh lịch tự động: ngày chạy đúng dd/MM, vai trò phải còn tồn tại
        public void UpdateSettings(UpdateHolidaySettingDto dto)
        {
            _logger.LogInformation($"{nameof(UpdateSettings)} dto={JsonSerializer.Serialize(dto)}");
            var runDate = dto.RunDate?.Trim() ?? String.Empty;
            if (!TryParseRunDate(runDate, out _, out _) || !_khoDbContext.Roles.Any(r => r.Name == dto.NotifyRoleName))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            }
            var settings = FindSettingRows();
            var oldData = FindSettings();
            var currentUserId = getCurrentUserId();
            var now = GetVietnamTime();
            var newValues = new Dictionary<string, string>
            {
                [BusinessRuleConst.CODE_HOLIDAY_RUN_DATE] = runDate,
                [BusinessRuleConst.CODE_HOLIDAY_COMPENSATORY_ENABLED] = dto.CompensatoryEnabled.ToString().ToLowerInvariant(),
                [BusinessRuleConst.CODE_HOLIDAY_NOTIFY_ROLE] = dto.NotifyRoleName,
            };
            foreach (var (code, value) in newValues)
            {
                var setting = settings[code];
                if (setting.TextValue == value)
                {
                    continue;
                }
                setting.TextValue = value;
                setting.ModifiedBy = currentUserId;
                setting.ModifiedDate = now;
            }
            AddAuditLog(AuditLogConstants.ACTION_HOLIDAY_SETTING_UPDATE, AuditLogConstants.ACTION_TYPE_UPDATE, "Sửa cài đặt sinh lịch nghỉ tự động", oldData,
                new { RunDate = runDate, dto.CompensatoryEnabled, dto.NotifyRoleName });
            _khoDbContext.SaveChanges();
        }

        // Ngày chạy dạng dd/MM; kiểm với năm nhuận để 29/02 hợp lệ (năm thường thì job chạy ngày cuối tháng)
        public static bool TryParseRunDate(string? value, out int day, out int month)
        {
            day = 0;
            month = 0;
            if (!DateTime.TryParseExact($"{value}/{HolidayConst.LEAP_REFERENCE_YEAR}", $"{BusinessRuleConst.RUN_DATE_FORMAT}/yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return false;
            }
            day = date.Day;
            month = date.Month;
            return true;
        }

        public static bool IsWeekend(DateTime date)
        {
            return date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday;
        }

        private Dictionary<string, BusinessRule> FindSettingRows()
        {
            var settings = _khoDbContext.BusinessRules
                .Where(r => r.Group == BusinessRuleConst.GROUP_HOLIDAY)
                .ToDictionary(r => r.Code);
            if (!settings.ContainsKey(BusinessRuleConst.CODE_HOLIDAY_RUN_DATE)
                || !settings.ContainsKey(BusinessRuleConst.CODE_HOLIDAY_COMPENSATORY_ENABLED)
                || !settings.ContainsKey(BusinessRuleConst.CODE_HOLIDAY_NOTIFY_ROLE))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleNotFound);
            }
            return settings;
        }

        // Dương lịch: ngày đó năm Y; âm lịch: thử năm âm Y−1 rồi Y, lấy ngày rơi vào năm Y (28 Chạp năm âm trước nằm đầu năm Y)
        private static DateTime? FindRuleStartDate(HolidayRule rule, int year)
        {
            if (rule.CalendarType == HolidayConst.CALENDAR_SOLAR)
            {
                return rule.Day <= DateTime.DaysInMonth(year, rule.Month) ? new DateTime(year, rule.Month, rule.Day) : null;
            }
            return new[] { year - 1, year }
                .Select(lunarYear => LunarCalendarUtils.LunarToSolar(rule.Day, rule.Month, lunarYear))
                .FirstOrDefault(date => date?.Year == year);
        }

        private void ApplyHolidayInfo(Holiday holiday, DateTime fromDate, DateTime toDate, string name, int kind)
        {
            name = name?.Trim() ?? String.Empty;
            if (name.Length == 0 || name.Length > HolidayConst.NAME_MAX_LENGTH || !HolidayConst.KIND_NAMES.ContainsKey(kind))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            }
            fromDate = fromDate.Date;
            toDate = toDate.Date;
            if (fromDate > toDate)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayDateRange);
            }
            if (fromDate.Year != holiday.Year || toDate.Year != holiday.Year)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayOutOfYear);
            }
            if (kind == HolidayConst.KIND_COMPENSATORY_WORK && EachDate(fromDate, toDate).Any(d => !IsWeekend(d)))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorCompensatoryWorkNotWeekend);
            }
            holiday.FromDate = fromDate;
            holiday.ToDate = toDate;
            holiday.Name = name;
            holiday.Kind = kind;
        }

        private static void ApplyRuleInfo(HolidayRule rule, string name, int calendarType, int day, int month, int dayCount, int fromYear, string? note, bool isActive)
        {
            name = name?.Trim() ?? String.Empty;
            note = String.IsNullOrWhiteSpace(note) ? null : note.Trim();
            if (name.Length == 0 || name.Length > HolidayConst.NAME_MAX_LENGTH || note?.Length > HolidayConst.NOTE_MAX_LENGTH
                || !HolidayConst.CALENDAR_NAMES.ContainsKey(calendarType)
                || fromYear < HolidayConst.MIN_YEAR || fromYear > HolidayConst.MAX_YEAR)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            }
            if (dayCount < 1 || dayCount > HolidayConst.MAX_DAY_COUNT)
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorHolidayDayCount);
            }
            if (calendarType == HolidayConst.CALENDAR_LUNAR)
            {
                if (month < 1 || month > HolidayConst.LUNAR_MONTHS_PER_YEAR || day < 1 || day > HolidayConst.LUNAR_MAX_DAY)
                {
                    throw new UserFriendlyException(ErrorCodes.CategoryErrorLunarDateInvalid);
                }
            }
            else if (month < 1 || month > HolidayConst.MONTHS_PER_YEAR || day < 1 || day > DateTime.DaysInMonth(HolidayConst.LEAP_REFERENCE_YEAR, month))
            {
                throw new UserFriendlyException(ErrorCodes.CategoryErrorRuleValueInvalid);
            }
            rule.Name = name;
            rule.CalendarType = calendarType;
            rule.Day = day;
            rule.Month = month;
            rule.DayCount = dayCount;
            rule.FromYear = fromYear;
            rule.Note = note;
            rule.IsActive = isActive;
        }

        private static IEnumerable<DateTime> EachDate(DateTime fromDate, DateTime toDate)
        {
            for (var date = fromDate.Date; date <= toDate.Date; date = date.AddDays(1))
            {
                yield return date;
            }
        }
    }
}
