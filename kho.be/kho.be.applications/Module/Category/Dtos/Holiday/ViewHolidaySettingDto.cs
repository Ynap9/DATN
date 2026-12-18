namespace kho.be.applications.Module.Category.Dtos.Holiday
{
    public class ViewHolidaySettingDto
    {
        // Ngày chạy hằng năm dạng dd/MM
        public string RunDate { get; set; } = String.Empty;
        public bool CompensatoryEnabled { get; set; }
        public string NotifyRoleName { get; set; } = String.Empty;
    }
}
