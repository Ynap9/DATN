namespace kho.be.shared.Settings
{
    public class OpenSearchSettings
    {
        // Trống là chưa cấu hình: tìm toàn văn tạm ngừng, các chức năng khác vẫn chạy
        public string Url { get; set; } = String.Empty;
        public string UserName { get; set; } = String.Empty;
        public string Password { get; set; } = String.Empty;
        // Tiền tố tên chỉ mục, để nhiều môi trường dùng chung một máy chủ mà không lẫn dữ liệu
        public string IndexPrefix { get; set; } = String.Empty;
        // SHA-256 của chứng thư máy chủ khi máy chủ dùng chứng thư tự ký; trống thì kiểm chứng thư theo cách thông thường
        public string CertificateSha256 { get; set; } = String.Empty;
    }
}
