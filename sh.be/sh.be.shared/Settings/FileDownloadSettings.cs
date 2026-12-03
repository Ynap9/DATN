namespace sh.be.shared.Settings
{
    public class FileDownloadSettings
    {
        // Host nội bộ tin cậy được phép tải PDF dù phân giải ra IP nội bộ (host của kho S3 hệ thống luôn được phép)
        public List<string> AllowedPrivateHosts { get; set; } = [];
    }
}
