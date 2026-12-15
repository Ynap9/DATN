using kho.be.shared.Constants.DigitalSignature;

namespace kho.be.shared.Settings
{
    public class DigitalSignatureSettings
    {
        public TimestampSettings Tsa { get; set; } = new();
        public TrustSettings Trust { get; set; } = new();
        public RevocationSettings Revocation { get; set; } = new();
        public SigningFileSettings Files { get; set; } = new();
    }

    public class TimestampSettings
    {
        public string Url { get; set; } = TimestampConst.DEFAULT_URL;
    }

    public class TrustSettings
    {
        public List<CaPinSettings> Cas { get; set; } = new();
        public List<string> AllowedPolicies { get; set; } = new();
        public bool EnforcePolicies { get; set; }
    }

    public class RevocationSettings
    {
        public List<string> AllowedHosts { get; set; } = new();
        public int ClockSkewMinutes { get; set; } = RevocationConst.DEFAULT_CLOCK_SKEW_MINUTES;
        // Dung sai riêng cho thisUpdate đi trước giờ thật: có máy của responder chạy nhanh hơn dung sai chung, còn hạn nextUpdate vẫn xét theo ClockSkewMinutes
        public int FutureToleranceMinutes { get; set; } = RevocationConst.DEFAULT_FUTURE_TOLERANCE_MINUTES;
    }

    public class CaPinSettings
    {
        public string File { get; set; } = string.Empty;
        public string Sha256 { get; set; } = string.Empty;
        public string Role { get; set; } = CertificateConst.ROLE_ROOT;
    }

    public class SigningFileSettings
    {
        public int MaxMegabytes { get; set; } = SigningBatchConst.DEFAULT_MAX_FILE_MEGABYTES;
        public int InflightMegabytes { get; set; } = SigningBatchConst.DEFAULT_INFLIGHT_MEGABYTES;
    }
}
