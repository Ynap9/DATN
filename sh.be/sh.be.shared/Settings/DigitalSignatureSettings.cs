using sh.be.shared.Constants.DigitalSignature;

namespace sh.be.shared.Settings
{
    public class DigitalSignatureSettings
    {
        public TimestampSettings Tsa { get; set; } = new();
        public TrustSettings Trust { get; set; } = new();
        public SigningFileSettings Files { get; set; } = new();
    }

    public class TimestampSettings
    {
        public string Url { get; set; } = TimestampConst.DEFAULT_URL;
    }

    public class TrustSettings
    {
        public List<CaPinSettings> Cas { get; set; } = new();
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
