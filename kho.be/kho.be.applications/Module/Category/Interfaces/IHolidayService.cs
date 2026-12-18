using kho.be.applications.Module.Category.Dtos.Holiday;

namespace kho.be.applications.Module.Category.Interfaces
{
    public interface IHolidayService
    {
        ViewHolidayYearDto FindYear(int year);
        void Generate(int year);
        void Confirm(int year);
        void CreateHoliday(CreateHolidayDto dto);
        void UpdateHoliday(int id, UpdateHolidayDto dto);
        void DeleteHoliday(int id);
        List<ViewHolidayRuleDto> FindRules();
        void CreateRule(CreateHolidayRuleDto dto);
        void UpdateRule(int id, UpdateHolidayRuleDto dto);
        ViewHolidaySettingDto FindSettings();
        void UpdateSettings(UpdateHolidaySettingDto dto);
    }
}
