namespace sh.be.shared.HttpRequest.Error
{
    // Câu lỗi hiện cho người dùng khi bên thứ 3 lỗi mà không đi qua UserFriendlyException (ví dụ redirect sau OAuth Google)
    public static class ExternalErrorMessages
    {
        public const string GoogleAuthorizationCanceled = "Bạn đã huỷ cấp quyền Google";
        public const string GoogleAuthorizationFailed = "Kết nối Google thất bại, thử lại sau";
        // Câu lỗi Google trả về dài thì cắt còn ngần này ký tự trước khi đưa lên URL
        public const int GoogleMessageMaxLength = 200;
    }
}
