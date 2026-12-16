using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    public class CertificateValidatorExternal : ICertificateValidatorExternal
    {
        private readonly ILogger<CertificateValidatorExternal> _logger;
        private readonly IRevocationExternal _revocationExternal;
        private readonly DigitalSignatureSettings _settings;
        private readonly X509Certificate2Collection _roots = new();
        private readonly X509Certificate2Collection _intermediateCas = new();
        private readonly int _configuredCount;

        public CertificateValidatorExternal(IOptions<DigitalSignatureSettings> settings, IRevocationExternal revocationExternal, ILogger<CertificateValidatorExternal> logger)
        {
            _logger = logger;
            _revocationExternal = revocationExternal;
            _settings = settings.Value;
            var pins = _settings.Trust.Cas.Count > 0 ? _settings.Trust.Cas : CertificateConst.DEFAULT_CAS;
            _configuredCount = pins.Count;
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

        // Số CA ghim cấu hình so với số nạp được, để chẩn đoán thiếu file hoặc sai mã SHA-256
        public PinnedCaSummaryDto GetPinnedSummary()
        {
            return new PinnedCaSummaryDto { ConfiguredCount = _configuredCount, RootCount = _roots.Count, IntermediateCount = _intermediateCas.Count };
        }

        // Hỏi OCSP cho CA trung gian đầu tiên (do Root ghim phát hành); không có CA trung gian thì null
        public async Task<RevocationResultDto?> CheckPinnedOcspAsync(CancellationToken cancellationToken)
        {
            var intermediate = _intermediateCas.Count > 0 ? _intermediateCas[0] : null;
            var chain = intermediate == null ? null : FindChain(intermediate, DateTime.UtcNow);
            if (chain == null || chain.Count < 2)
            {
                return null;
            }

            using var subject = X509CertificateLoader.LoadCertificate(chain[0]);
            using var issuer = X509CertificateLoader.LoadCertificate(chain[1]);
            return await _revocationExternal.CheckAsync(subject, [issuer], cancellationToken);
        }

        public X509Certificate2 LoadTrusted(string base64, DateTime verificationTimeUtc)
        {
            var certificate = Load(base64);
            if (!IsTrusted(certificate, verificationTimeUtc))
            {
                certificate.Dispose();
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorUntrustedCertificate);
            }
            if (certificate.GetRSAPublicKey() == null)
            {
                certificate.Dispose();
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateNotRsa);
            }
            return certificate;
        }

        // Chứng thư tin cậy khi dựng được chuỗi tới một Root ghim
        public bool IsTrusted(X509Certificate2 certificate, DateTime verificationTimeUtc)
        {
            return FindChain(certificate, verificationTimeUtc) != null;
        }

        // Dựng chuỗi người ký → CA trung gian ghim để nhúng vào CMS; includeRoot thêm cả Root khi cần làm issuer cho bước kiểm sau
        public List<X509Certificate2> BuildTrustedChain(X509Certificate2 certificate, DateTime verificationTimeUtc, bool includeRoot = false)
        {
            var chain = FindChain(certificate, verificationTimeUtc) ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorUntrustedCertificate);
            return chain.Take(includeRoot ? chain.Count : chain.Count - 1).Select(rawData => X509CertificateLoader.LoadCertificate(rawData)).ToList();
        }

        // Kiểm chứng thư trước khi ký: quyền ký, policy, độ dài khoá, trạng thái thu hồi của người ký và từng CA trung gian
        public async Task<CertificateCheckDto> CheckForSigningAsync(X509Certificate2 certificate, DateTime verificationTimeUtc, CancellationToken cancellationToken)
        {
            var keyUsage = certificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
            if (keyUsage != null && !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.DigitalSignature) && !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.NonRepudiation))
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorInvalidCertificate, RevocationConst.KEY_USAGE_MESSAGE);
            }

            var policies = new List<string>();
            if (certificate.Extensions[RevocationConst.OID_CERTIFICATE_POLICIES] is { } policyExtension)
            {
                var policyReader = new AsnReader(policyExtension.RawData, AsnEncodingRules.DER).ReadSequence();
                while (policyReader.HasData)
                {
                    policies.Add(policyReader.ReadSequence().ReadObjectIdentifier());
                }
            }
            var allowedPolicies = _settings.Trust.AllowedPolicies.Count > 0 ? _settings.Trust.AllowedPolicies : RevocationConst.DEFAULT_ALLOWED_POLICIES;
            if (!policies.Any(allowedPolicies.Contains))
            {
                if (_settings.Trust.EnforcePolicies)
                {
                    throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificatePolicyNotAllowed);
                }
                _logger.LogWarning(string.Format(RevocationConst.POLICY_WARNING, certificate.Subject, string.Join(", ", policies)));
            }

            // QCVN 16:2025 bảng 5: chỉ chặn lúc ký; file đã ký bằng khoá ngắn hơn vẫn kiểm được và chỉ bị cảnh báo
            if (certificate.GetRSAPublicKey()?.KeySize < RevocationConst.MIN_RSA_KEY_BITS)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateKeyTooShort);
            }

            var chain = (FindChain(certificate, verificationTimeUtc) ?? throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorUntrustedCertificate))
                .Select(rawData => X509CertificateLoader.LoadCertificate(rawData)).ToList();
            try
            {
                var nextUpdate = DateTime.MaxValue;
                for (var index = 0; index < chain.Count - 1; index++)
                {
                    var result = await _revocationExternal.CheckAsync(chain[index], chain.Skip(index + 1).ToList(), cancellationToken);
                    if (result.Status == RevocationConst.RESULT_REVOKED)
                    {
                        throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateRevoked);
                    }
                    if (result.Status != RevocationConst.RESULT_GOOD)
                    {
                        throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable);
                    }
                    nextUpdate = result.NextUpdateUtc < nextUpdate ? result.NextUpdateUtc : nextUpdate;
                }
                return new CertificateCheckDto { NextCheckAtUtc = nextUpdate.AddMinutes(-RevocationConst.REFRESH_BEFORE_MINUTES) };
            }
            finally
            {
                chain.ForEach(item => item.Dispose());
            }
        }

        // Thử lần lượt từng Root ghim, trả chuỗi (byte chứng thư) từ người ký tới Root đầu tiên dựng được
        private List<byte[]>? FindChain(X509Certificate2 certificate, DateTime verificationTimeUtc)
        {
            return _roots.Select(root => BuildChain(certificate, root, verificationTimeUtc)).FirstOrDefault(chain => chain != null);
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
        private List<byte[]>? BuildChain(X509Certificate2 certificate, X509Certificate2 root, DateTime verificationTimeUtc)
        {
            using var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.CustomTrustStore.Add(root);
            chain.ChainPolicy.ExtraStore.AddRange(_intermediateCas);
            chain.ChainPolicy.VerificationTime = verificationTimeUtc;
            if (!chain.Build(certificate) || !string.Equals(chain.ChainElements[^1].Certificate.Thumbprint, root.Thumbprint, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            return chain.ChainElements.Select(element => element.Certificate.RawData).ToList();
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
