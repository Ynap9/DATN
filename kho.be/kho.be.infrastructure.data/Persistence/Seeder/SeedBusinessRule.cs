using kho.be.domain.Module.Category.Entities;
using kho.be.domain.Module.Core.Entities;
using kho.be.infrastructure.data.Persistence.Db;
using kho.be.shared.Constants.Auth;
using kho.be.shared.Constants.Category;
using kho.be.shared.Constants.Core;
using kho.be.shared.Utils;

namespace kho.be.infrastructure.data.Persistence.Seeder
{
    // Quy tắc hạn / giới hạn, cài đặt sinh lịch nghỉ và quy tắc ngày lễ mặc định; chỉ thêm phần còn thiếu, không sửa giá trị quản trị đã đổi
    public static class SeedBusinessRule
    {
        // Quy tắc so theo mã; quy tắc ngày lễ chỉ nạp khi bảng còn trống, vì quản trị đổi tên / thêm thì không còn khoá nào để so
        public static void Seed(KhoDbContext dbContext)
        {
            var defaultRules = new List<BusinessRule>
            {
                Rule(BusinessRuleConst.GROUP_THU_NOP, BusinessRuleConst.CODE_SUBMISSION_REGISTER_CONFIRM, "Hạn xác nhận đăng ký nộp", 7,
                    BusinessRuleConst.UNIT_WORKING_DAY, BusinessRuleConst.DAY_TYPE_WORKING, "TT05 Đ21.4"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_READER_ACCOUNT_ISSUE, "Cấp tài khoản độc giả", 1,
                    BusinessRuleConst.UNIT_WORKING_DAY, BusinessRuleConst.DAY_TYPE_WORKING, "TT05 Đ35.2b"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_REQUEST_RECEIVE_REVIEW, "Tiếp nhận và xét duyệt yêu cầu", 6,
                    BusinessRuleConst.UNIT_WORKING_DAY, BusinessRuleConst.DAY_TYPE_WORKING, "TT05 Đ46.5"),
                Rule(BusinessRuleConst.GROUP_THU_NOP, BusinessRuleConst.CODE_SUBMISSION_PROCESS_APPROVE, "Hạn xử lý nghiệp vụ và phê duyệt", 60,
                    BusinessRuleConst.UNIT_CALENDAR_DAY, BusinessRuleConst.DAY_TYPE_CALENDAR, "TT05 Đ25.6"),
                Rule(BusinessRuleConst.GROUP_THU_NOP, BusinessRuleConst.CODE_SUBMISSION_DEADLINE_WARNING, "Cảnh báo đăng ký sát hạn nộp", 12,
                    BusinessRuleConst.UNIT_MONTH, null, "TT05 Đ20.2"),
                Rule(BusinessRuleConst.GROUP_THU_NOP, BusinessRuleConst.CODE_SUBMISSION_HISTORICAL_DEADLINE_YEARS, "Thời hạn nộp vào lưu trữ lịch sử", 5,
                    BusinessRuleConst.UNIT_YEAR, null, "Luật Lưu trữ 2024 Đ17.3"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_REVIEW_PUBLIC, "Hạn xét duyệt: tài liệu công khai", 1,
                    BusinessRuleConst.UNIT_WORKING_DAY, BusinessRuleConst.DAY_TYPE_WORKING, "TT06 Đ25"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_REVIEW_COPY, "Hạn xét duyệt: bản sao", 2,
                    BusinessRuleConst.UNIT_WORKING_DAY, BusinessRuleConst.DAY_TYPE_WORKING, "TT06 Đ25"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_REVIEW_CONDITIONAL, "Hạn xét duyệt: tài liệu có điều kiện", 7,
                    BusinessRuleConst.UNIT_WORKING_DAY, BusinessRuleConst.DAY_TYPE_WORKING, "TT06 Đ25"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_REQUEST_MAX_DOSSIERS, "Số hồ sơ tối đa mỗi phiếu", 10,
                    BusinessRuleConst.UNIT_DOSSIER, null, "TT06 Đ22"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_READING_COPY_DURATION, "Thời hạn đọc bản đọc", 15,
                    BusinessRuleConst.UNIT_CALENDAR_DAY, BusinessRuleConst.DAY_TYPE_CALENDAR, "TT05 Đ36"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_READING_COPY_PURGE, "Tự xoá bản đọc sau khi hết hạn", 5,
                    BusinessRuleConst.UNIT_CALENDAR_DAY, BusinessRuleConst.DAY_TYPE_CALENDAR, "TT05 Đ37"),
                Rule(BusinessRuleConst.GROUP_HOI_DAP, BusinessRuleConst.CODE_QA_REJECT_THRESHOLD, "Ngưỡng điểm từ chối trả lời", 0.35m,
                    null, null, null),
                Setting(BusinessRuleConst.CODE_HOLIDAY_RUN_DATE, "Ngày chạy sinh lịch năm sau hằng năm", BusinessRuleConst.DEFAULT_HOLIDAY_RUN_DATE),
                Setting(BusinessRuleConst.CODE_HOLIDAY_COMPENSATORY_ENABLED, "Nghỉ bù khi lễ trùng cuối tuần", bool.TrueString.ToLowerInvariant()),
                Setting(BusinessRuleConst.CODE_HOLIDAY_NOTIFY_ROLE, "Vai trò nhận thông báo khi sinh xong", RoleConstants.ROLE_KHO_ADMIN),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_COPY_DOWNLOAD_DURATION, "Thời hạn tải bản sao", 15,
                    BusinessRuleConst.UNIT_CALENDAR_DAY, BusinessRuleConst.DAY_TYPE_CALENDAR, "TT05 Đ40.5"),
                Rule(BusinessRuleConst.GROUP_KHAI_THAC, BusinessRuleConst.CODE_INFO_CATALOG_MAX_FIELDS, "Số trường tin tối đa của danh mục cung cấp", 4,
                    BusinessRuleConst.UNIT_FIELD, null, "TT05 Đ44.1b"),
                Rule(BusinessRuleConst.GROUP_BAO_QUAN, BusinessRuleConst.CODE_SIGNATURE_EXPIRY_WARNING, "Báo chứng thư chữ ký số sắp hết hạn", 60,
                    BusinessRuleConst.UNIT_CALENDAR_DAY, BusinessRuleConst.DAY_TYPE_CALENDAR, null),
                Rule(BusinessRuleConst.GROUP_BAO_QUAN, BusinessRuleConst.CODE_BACKUP_RETENTION_MONTHS, "Thời gian giữ bản sao lưu đầy đủ hằng tháng", 12,
                    BusinessRuleConst.UNIT_MONTH, null, null),
            };
            var defaultHolidayRules = new List<HolidayRule>
            {
                HolidayRuleOf("Tết Dương lịch", HolidayConst.CALENDAR_SOLAR, 1, 1, 1, 2021, null),
                HolidayRuleOf("Tết Nguyên đán", HolidayConst.CALENDAR_LUNAR, 28, 12, 5, 2021,
                    "Bắt đầu 28 Chạp năm âm trước, 5 ngày; ngày chính thức theo thông báo hằng năm"),
                HolidayRuleOf("Giỗ Tổ Hùng Vương", HolidayConst.CALENDAR_LUNAR, 10, 3, 1, 2021, null),
                HolidayRuleOf("Ngày Chiến thắng", HolidayConst.CALENDAR_SOLAR, 30, 4, 1, 2021, null),
                HolidayRuleOf("Quốc tế Lao động", HolidayConst.CALENDAR_SOLAR, 1, 5, 1, 2021, null),
                HolidayRuleOf("Ngày Thương binh, liệt sĩ", HolidayConst.CALENDAR_SOLAR, 27, 7, 1, 2027, null),
                HolidayRuleOf("Quốc khánh", HolidayConst.CALENDAR_SOLAR, 2, 9, 2, 2021, "Thêm 1 ngày liền kề; trước hay sau theo thông báo hằng năm"),
                HolidayRuleOf("Ngày Văn hoá Việt Nam", HolidayConst.CALENDAR_SOLAR, 24, 11, 1, 2027, null),
            };

            var createdDate = DateTimeUtils.GetVietnamTime();
            var existingCodes = dbContext.BusinessRules.Select(r => r.Code).ToHashSet();
            var newRules = defaultRules
                .Select((r, index) =>
                {
                    r.SortOrder = index + 1;
                    r.CreatedBy = AuditLogConstants.SYSTEM_USER;
                    r.CreatedDate = createdDate;
                    return r;
                })
                .Where(r => !existingCodes.Contains(r.Code))
                .ToList();
            var newHolidayRules = dbContext.HolidayRules.Any()
                ? []
                : defaultHolidayRules.Select(r =>
                {
                    r.CreatedBy = AuditLogConstants.SYSTEM_USER;
                    r.CreatedDate = createdDate;
                    return r;
                }).ToList();

            if (newRules.Count == 0 && newHolidayRules.Count == 0)
            {
                return;
            }

            dbContext.BusinessRules.AddRange(newRules);
            dbContext.HolidayRules.AddRange(newHolidayRules);
            dbContext.AuditLogs.Add(new AuditLog
            {
                Action = AuditLogConstants.ACTION_SEED_BUSINESS_RULE,
                ActionType = AuditLogConstants.ACTION_TYPE_CREATE,
                Content = $"Khởi tạo quy tắc: {newRules.Count} quy tắc / cài đặt, {newHolidayRules.Count} quy tắc ngày lễ",
                Source = nameof(SeedBusinessRule),
                CreatedDate = createdDate,
            });
            dbContext.SaveChanges();
        }

        private static BusinessRule Rule(string group, string code, string name, decimal value, string? unit, int? dayType, string? basis)
        {
            return new BusinessRule { Group = group, Code = code, Name = name, Value = value, Unit = unit, DayType = dayType, Basis = basis };
        }

        private static BusinessRule Setting(string code, string name, string textValue)
        {
            return new BusinessRule
            {
                Group = BusinessRuleConst.GROUP_HOLIDAY,
                Code = code,
                Name = name,
                TextValue = textValue,
                IsSystemSetting = true,
            };
        }

        private static HolidayRule HolidayRuleOf(string name, int calendarType, int day, int month, int dayCount, int fromYear, string? note)
        {
            return new HolidayRule
            {
                Name = name,
                CalendarType = calendarType,
                Day = day,
                Month = month,
                DayCount = dayCount,
                FromYear = fromYear,
                Note = note,
                IsActive = true,
            };
        }
    }
}
