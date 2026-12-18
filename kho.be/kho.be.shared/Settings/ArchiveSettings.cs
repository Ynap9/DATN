namespace kho.be.shared.Settings
{
    // Mã / tên cơ quan lưu trữ của kho, ghi vào gói AIP (agent ARCHIVIST, arcFileCode)
    public class ArchiveSettings
    {
        public string Code { get; set; } = String.Empty;
        public string Name { get; set; } = String.Empty;
    }
}
