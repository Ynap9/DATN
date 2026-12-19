namespace kho.be.applications.Module.Usage.Dtos.AccessLog
{
    public class ViewAccessLogDto
    {
        public long Id { get; set; }
        public DateTime CreatedDate { get; set; }
        public string? UserId { get; set; }
        // Họ tên chụp lúc ghi
        public string? UserName { get; set; }
        // Tên đăng nhập hiện tại của tài khoản
        public string? Account { get; set; }
        public int Action { get; set; }
        public string ActionName { get; set; } = String.Empty;
        public int DossierId { get; set; }
        public int? DocumentId { get; set; }
        public string FileCode { get; set; } = String.Empty;
        public string? DocId { get; set; }
        // Phần mã văn bản sau mã hồ sơ (".1"); mã văn bản không bắt đầu bằng mã hồ sơ thì là cả mã
        public string? DocIdSuffix { get; set; }
        public string? IpAddress { get; set; }
    }
}
