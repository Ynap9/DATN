using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.infrastructure.external.DigitalSignature.Implements
{
    public class CertificateValidatorExternal : ICertificateValidatorExternal
    {
        private readonly ILogger<CertificateValidatorExternal> _logger;
        private readonly X509Certificate2Collection _roots = new();
        private readonly X509Certificate2Collection _intermediateCas = new();

        public CertificateValidatorExternal(IOptions<DigitalSignatureSettings> settings, ILogger<CertificateValidatorExternal> logger)
        {
            _logger = logger;
            var pins = settings.Value.Trust.Cas.Count > 0 ? settings.Value.Trust.Cas : CertificateConst.DEFAULT_CAS;
            foreach (var pin in pins)
            {
                var ca = LoadPinned(pin.File, pin.Sha256);
                if (ca != null)
                {
                    (string.Equals(pin.Role, CertificateConst.ROLE_ROOT, StringComparison.OrdinalIgnoreCase) ? _roots : _intermediateCas).Add(ca);
                }
            }
            _logger.LogInformation($"{nameof(CertificateValidatorExternal)}, roots={_roots.Count}, intermediateCas={_intermediateCas.Count}");
        }

        public X509Certificate2 LoadTrusted(string base64, DateTime verificationTimeUtc)
        {
            var certificate = Load(base64);
            if (!IsTrusted(certificate, verificationTimeUtc))
            {
                certificate.Dispose();
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorUntrustedCertificate);
            }
            return certificate;
        }

        // Chứng thư tin cậy khi dựng được chuỗi tới một Root ghim
        public bool IsTrusted(X509Certificate2 certificate, DateTime verificationTimeUtc)
        {
            return _roots.Any(root => ChainsToRoot(certificate, root, verificationTimeUtc));
        }

        private static X509Certificate2 Load(string base64)
        {
            if (string.IsNullOrWhiteSpace(base64))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorInvalidCertificate);
            }
            try
            {
                return X509CertificateLoader.LoadCertificate(Convert.FromBase64String(base64.Trim()));
            }
            catch (Exception ex) when (ex is FormatException or CryptographicException)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorInvalidCertificate);
            }
        }

        // Dựng chuỗi tới đúng Root này, các Intermediate ghim làm điểm nối
        private bool ChainsToRoot(X509Certificate2 certificate, X509Certificate2 root, DateTime verificationTimeUtc)
        {
            using var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.CustomTrustStore.Add(root);
            chain.ChainPolicy.ExtraStore.AddRange(_intermediateCas);
            chain.ChainPolicy.VerificationTime = verificationTimeUtc;
            if (!chain.Build(certificate))
            {
                return false;
            }
            return string.Equals(chain.ChainElements[^1].Certificate.Thumbprint, root.Thumbprint, StringComparison.OrdinalIgnoreCase);
        }

        private X509Certificate2? LoadPinned(string fileName, string sha256)
        {
            var path = Path.Combine(AppContext.BaseDirectory, CertificateConst.CERTIFICATE_FOLDER, fileName);
            if (!File.Exists(path))
            {
                _logger.LogWarning($"{nameof(LoadPinned)}, missing file {fileName}");
                return null;
            }
            try
            {
                var text = File.ReadAllText(path);
                var certificate = text.Contains("BEGIN CERTIFICATE")
                    ? X509Certificate2.CreateFromPem(text)
                    : X509CertificateLoader.LoadCertificateFromFile(path);
                if (string.Equals(certificate.GetCertHashString(HashAlgorithmName.SHA256), sha256, StringComparison.OrdinalIgnoreCase))
                {
                    return certificate;
                }
                _logger.LogWarning($"{nameof(LoadPinned)}, pin mismatch {fileName}");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"{nameof(LoadPinned)}, cannot load {fileName}");
                return null;
            }
        }
    }
}
