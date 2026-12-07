using sh.be.shared.Constants.Ai;

namespace sh.be.shared.Settings
{
    public class AiOcrSettings
    {
        public string BaseUrl { get; set; } = String.Empty;
        public string InternalKey { get; set; } = String.Empty;
        // Một văn bản có thể gọi model nhiều lần (mỗi trường, mỗi trang) nên giờ chờ dài hơn một lệnh HTTP thường
        public int TimeoutSeconds { get; set; } = AiOcrConst.DEFAULT_TIMEOUT_SECONDS;
        // Phải bằng OCR_FIELD_CONCURRENCY của sh.ai: sh.be giữ đúng số chỗ gọi model cho mỗi văn bản theo số này
        public int FieldConcurrency { get; set; } = AiOcrConst.FIELD_CONCURRENCY_DEFAULT;
    }
}
