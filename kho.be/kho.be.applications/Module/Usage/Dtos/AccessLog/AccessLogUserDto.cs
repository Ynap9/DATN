namespace kho.be.applications.Module.Usage.Dtos.AccessLog
{
    // Người đã có dòng nhật ký, cho ô lọc người
    public class AccessLogUserDto
    {
        public string UserId { get; set; } = String.Empty;
        public string UserName { get; set; } = String.Empty;
    }
}
