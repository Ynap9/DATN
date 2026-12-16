using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Ocsp;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Extension;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using X509Certificate = Org.BouncyCastle.X509.X509Certificate;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    public class RevocationExternal : IRevocationExternal
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptions<DigitalSignatureSettings> _settings;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<RevocationExternal> _logger;

        public RevocationExternal(IHttpClientFactory httpClientFactory, IOptions<DigitalSignatureSettings> settings, TimeProvider timeProvider, ILogger<RevocationExternal> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        // Tải CRL của CA phát hành chứng thư từ địa chỉ trong chứng thư (chỉ host cho phép), kiểm chữ ký CA và thời hiệu
        public async Task<CrlResultDto> FetchCrlAsync(X509Certificate2 certificate, X509Certificate2 issuer, CancellationToken cancellationToken)
        {
            UserFriendlyException Unavailable(string reason)
            {
                _logger.LogWarning($"{nameof(FetchCrlAsync)}, subject={certificate.Subject}, reason={reason}");
                return new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable);
            }

            var settings = _settings.Value.Revocation;
            var allowedHosts = settings.AllowedHosts.Count > 0 ? settings.AllowedHosts : RevocationConst.DEFAULT_ALLOWED_HOSTS;
            var parser = new X509CertificateParser();
            var subject = parser.ReadCertificate(certificate.RawData);
            var distributionPoints = subject.GetExtensionValue(X509Extensions.CrlDistributionPoints);
            var crlUrl = (distributionPoints == null ? [] : CrlDistPoint.GetInstance(X509ExtensionUtilities.FromExtensionValue(distributionPoints)).GetDistributionPoints()
                    .Select(point => point.DistributionPointName)
                    .Where(name => name?.PointType == DistributionPointName.FullName)
                    .SelectMany(name => GeneralNames.GetInstance(name.Name).GetNames())
                    .Where(name => name.TagNo == GeneralName.UniformResourceIdentifier)
                    .Select(name => DerIA5String.GetInstance(name.Name).GetString()))
                .Select(uri => new Uri(uri))
                .FirstOrDefault(uri => allowedHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
                ?? throw Unavailable("không có địa chỉ CRL thuộc host cho phép");

            byte[] crlBytes;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    using var response = await _httpClientFactory.CreateClient(RevocationConst.HTTP_CLIENT_NAME).GetAsync(crlUrl, cancellationToken);
                    response.EnsureSuccessStatusCode();
                    crlBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, $"{nameof(FetchCrlAsync)}, url={crlUrl}, attempt={attempt}");
                    if (attempt >= RevocationConst.MAX_ATTEMPTS)
                    {
                        throw Unavailable("không tải được CRL");
                    }
                }
            }
            if (crlBytes.Length == 0 || crlBytes.Length > RevocationConst.CRL_MAX_BYTES)
            {
                throw Unavailable($"CRL có cỡ {crlBytes.Length} byte, ngoài giới hạn nhúng");
            }

            try
            {
                var crl = new X509CrlParser().ReadCrl(crlBytes);
                crl.Verify(parser.ReadCertificate(issuer.RawData).GetPublicKey());
                var now = _timeProvider.GetUtcNow().UtcDateTime;
                var skew = TimeSpan.FromMinutes(settings.ClockSkewMinutes);
                var thisUpdate = DateTime.SpecifyKind(crl.ThisUpdate, DateTimeKind.Utc);
                var nextUpdate = crl.NextUpdate == null ? (DateTime?)null : DateTime.SpecifyKind(crl.NextUpdate.Value, DateTimeKind.Utc);
                if (thisUpdate > now + TimeSpan.FromMinutes(settings.FutureToleranceMinutes) || nextUpdate == null || nextUpdate < now - skew)
                {
                    throw Unavailable($"CRL ngoài thời hiệu, thisUpdate={thisUpdate:O}, nextUpdate={nextUpdate:O}");
                }
                return new CrlResultDto { Bytes = crlBytes, ThisUpdateUtc = thisUpdate, NextUpdateUtc = nextUpdate.Value };
            }
            catch (Exception ex) when (ex is not UserFriendlyException)
            {
                throw Unavailable($"không đọc được CRL: {ex.GetType().Name} {ex.Message}");
            }
        }

        // Hỏi OCSP có nonce tới host cho phép, kiểm chữ ký responder, nonce, thời hiệu rồi trả trạng thái của chứng thư
        public async Task<RevocationResultDto> CheckAsync(X509Certificate2 certificate, IReadOnlyList<X509Certificate2> issuers, CancellationToken cancellationToken)
        {
            UserFriendlyException Unavailable(string reason)
            {
                _logger.LogWarning($"{nameof(CheckAsync)}, subject={certificate.Subject}, reason={reason}");
                return new UserFriendlyException(ErrorCodes.DigitalSignatureErrorCertificateStatusUnavailable);
            }

            var settings = _settings.Value.Revocation;
            var allowedHosts = settings.AllowedHosts.Count > 0 ? settings.AllowedHosts : RevocationConst.DEFAULT_ALLOWED_HOSTS;
            var ocspUrl = certificate.Extensions.OfType<X509AuthorityInformationAccessExtension>().FirstOrDefault()?.EnumerateOcspUris()
                .Select(uri => new Uri(uri))
                .FirstOrDefault(uri => allowedHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
                ?? throw Unavailable("không có địa chỉ OCSP thuộc host cho phép");

            var nonce = RandomNumberGenerator.GetBytes(RevocationConst.NONCE_BYTES);
            var parser = new X509CertificateParser();
            var subject = parser.ReadCertificate(certificate.RawData);
            var issuerCertificates = issuers.Select(issuer => parser.ReadCertificate(issuer.RawData)).ToList();
            var requestGenerator = new OcspReqGenerator();
            requestGenerator.AddRequest(new CertificateID(CertificateID.HashSha1, issuerCertificates[0], subject.SerialNumber));
            var extensions = new X509ExtensionsGenerator();
            extensions.AddExtension(OcspObjectIdentifiers.PkixOcspNonce, false, new DerOctetString(nonce));
            requestGenerator.SetRequestExtensions(extensions.Generate());
            var requestBytes = requestGenerator.Generate().GetEncoded();

            byte[] responseBytes;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    using var content = new ByteArrayContent(requestBytes);
                    content.Headers.ContentType = new MediaTypeHeaderValue(RevocationConst.OCSP_REQUEST_CONTENT_TYPE);
                    using var response = await _httpClientFactory.CreateClient(RevocationConst.HTTP_CLIENT_NAME).PostAsync(ocspUrl, content, cancellationToken);
                    response.EnsureSuccessStatusCode();
                    responseBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                    break;
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, $"{nameof(CheckAsync)}, url={ocspUrl}, attempt={attempt}");
                    if (attempt >= RevocationConst.MAX_ATTEMPTS)
                    {
                        throw Unavailable("không gọi được OCSP");
                    }
                }
            }

            try
            {
                if (new OcspResp(responseBytes) is not { Status: OcspRespStatus.Successful } ocspResponse || ocspResponse.GetResponseObject() is not BasicOcspResp basic)
                {
                    throw Unavailable("phản hồi OCSP không thành công");
                }

                var nonceExtension = basic.GetExtensionValue(OcspObjectIdentifiers.PkixOcspNonce);
                var echoedNonce = nonceExtension == null ? null : (Asn1Object.FromByteArray(nonceExtension.GetOctets()) as Asn1OctetString)?.GetOctets();
                if (echoedNonce == null || !echoedNonce.AsSpan().SequenceEqual(nonce))
                {
                    throw Unavailable("nonce phản hồi không khớp");
                }

                var now = _timeProvider.GetUtcNow().UtcDateTime;
                bool SignedBy(X509Certificate signed, X509Certificate signer)
                {
                    try
                    {
                        signed.Verify(signer.GetPublicKey());
                        return true;
                    }
                    catch (Exception)
                    {
                        return false;
                    }
                }
                var isSignerTrusted = issuerCertificates.Any(issuer => basic.Verify(issuer.GetPublicKey()))
                    || (basic.GetCerts() ?? []).Any(responder => (responder.GetExtendedKeyUsage()?.Contains(new DerObjectIdentifier(RevocationConst.OID_OCSP_SIGNING)) ?? false)
                        && responder.IsValid(now) && issuerCertificates.Any(issuer => SignedBy(responder, issuer)) && basic.Verify(responder.GetPublicKey()));
                if (!isSignerTrusted)
                {
                    throw Unavailable("chữ ký responder không thuộc CA tin cậy");
                }

                var single = basic.Responses.FirstOrDefault(r => r.GetCertID().SerialNumber.Equals(subject.SerialNumber) && r.GetCertID().MatchesIssuer(issuerCertificates[0]))
                    ?? throw Unavailable("phản hồi không có trạng thái của chứng thư");
                var skew = TimeSpan.FromMinutes(settings.ClockSkewMinutes);
                var thisUpdate = DateTime.SpecifyKind(single.ThisUpdate, DateTimeKind.Utc);
                var nextUpdate = single.NextUpdate.HasValue ? DateTime.SpecifyKind(single.NextUpdate.Value, DateTimeKind.Utc) : (DateTime?)null;
                if (thisUpdate > now + TimeSpan.FromMinutes(settings.FutureToleranceMinutes) || nextUpdate == null || nextUpdate < now - skew)
                {
                    throw Unavailable($"phản hồi ngoài thời hiệu, thisUpdate={thisUpdate:O}, nextUpdate={nextUpdate:O}");
                }

                return new RevocationResultDto
                {
                    Status = single.GetCertStatus() switch
                    {
                        null => RevocationConst.RESULT_GOOD,
                        RevokedStatus => RevocationConst.RESULT_REVOKED,
                        _ => RevocationConst.RESULT_UNKNOWN,
                    },
                    ProducedAtUtc = DateTime.SpecifyKind(basic.ProducedAt, DateTimeKind.Utc),
                    ThisUpdateUtc = thisUpdate,
                    NextUpdateUtc = nextUpdate.Value,
                    ResponseBytes = responseBytes,
                };
            }
            catch (Exception ex) when (ex is not UserFriendlyException)
            {
                throw Unavailable($"không đọc được phản hồi OCSP: {ex.GetType().Name} {ex.Message}");
            }
        }
    }
}
