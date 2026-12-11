namespace kho.be.shared.HttpRequest.Error
{
    // Câu cho người dùng khi lỗi tạm thời của bên thứ 3 vẫn còn sau khi đã thử lại hết lượt
    public static class TransientErrorMessages
    {
        public const string RetryExhausted = "Hệ thống đang bận, đã thử lại nhiều lần không thành công, vui lòng chạy lại sau";
    }
}
