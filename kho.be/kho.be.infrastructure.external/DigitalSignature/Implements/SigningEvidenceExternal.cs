using Microsoft.Extensions.Logging;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Exception;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    public class SigningEvidenceExternal : ISigningEvidenceExternal
    {
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly IRevocationExternal _revocationExternal;
        private readonly ITimestampExternal _timestampExternal;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<SigningEvidenceExternal> _logger;
        private readonly ConcurrentDictionary<string, Slot<RevocationResultDto>> _ocspSlots = new();
        private readonly ConcurrentDictionary<string, Slot<CrlResultDto>> _crlSlots = new();
        // Chứng thư TSA đã gặp trong các token: muốn ghi bằng chứng của TSA trước khi ký thì phải biết trước máy nào đóng dấu
        private readonly ConcurrentDictionary<string, byte[]> _timestampCertificates = new();
        private readonly SemaphoreSlim _probeGate = new(1, 1);

        public SigningEvidenceExternal(ICertificateValidatorExternal certificateValidatorExternal, IRevocationExternal revocationExternal, ITimestampExternal timestampExternal,
            TimeProvider timeProvider, ILogger<SigningEvidenceExternal> logger)
        {
            _certificateValidatorExternal = certificateValidatorExternal;
            _revocationExternal = revocationExternal;
            _timestampExternal = timestampExternal;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        private record Entry<T>(T Value, DateTime RequestedUtc);

        private class Slot<T> where T : class
        {
            public SemaphoreSlim Gate { get; } = new(1, 1);
            public volatile Entry<T>? Current;
        }

        // Gom bằng chứng để ghi vào phần được ký: chuỗi người ký là bắt buộc (lỗi thì ném 637), CRL Root và chuỗi TSA là bổ sung
        public async Task<DssEvidenceDto> CollectBeforeSigningAsync(X509Certificate2 signer, CancellationToken cancellationToken)
        {
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var notBeforeUtc = nowUtc.AddSeconds(-PdfSigningConst.PRE_SIGNING_EVIDENCE_MAX_AGE_SECONDS);
            var evidence = new DssEvidenceDto();
            await AddSignerAsync(evidence, signer, nowUtc, notBeforeUtc, cancellationToken);

            await ProbeTimestampCertificateAsync(cancellationToken);
            foreach (var raw in _timestampCertificates.Values)
            {
                using var tsaCertificate = X509CertificateLoader.LoadCertificate(raw);
                await TryAddTimestampAuthorityAsync(evidence, tsaCertificate, nowUtc, notBeforeUtc, cancellationToken);
            }
            return evidence;
        }

        // Bằng chứng ghi trước lúc ký chỉ đủ khi đã chứa chứng thư của máy TSA thực sự đóng dấu file này
        public bool CoversTimestamp(DssEvidenceDto evidence, byte[] timestampToken)
        {
            return ReadTimestampCertificate(timestampToken) is { } certificate
                && evidence.Certificates.Any(item => item.AsSpan().SequenceEqual(certificate.RawData));
        }

        // Gom bằng chứng cho một file đã có token TSA
        public async Task<DssEvidenceDto> CollectAsync(X509Certificate2 signer, byte[] timestampToken, DateTime timestampReceivedUtc, CancellationToken cancellationToken)
        {
            var evidence = new DssEvidenceDto();
            await AddSignerAsync(evidence, signer, timestampReceivedUtc, timestampReceivedUtc, cancellationToken);
            if (ReadTimestampCertificate(timestampToken) is { } tsaCertificate)
            {
                await TryAddTimestampAuthorityAsync(evidence, tsaCertificate, timestampReceivedUtc, timestampReceivedUtc, cancellationToken);
            }
            return evidence;
        }

        private async Task AddSignerAsync(DssEvidenceDto evidence, X509Certificate2 signer, DateTime atUtc, DateTime notBeforeUtc, CancellationToken cancellationToken)
        {
            var signerChain = _certificateValidatorExternal.BuildTrustedChain(signer, atUtc, true);
            try
            {
                await AddChainAsync(evidence, signerChain, notBeforeUtc, cancellationToken, true);
            }
            finally
            {
                signerChain.ForEach(certificate => certificate.Dispose());
            }
        }

        // Lần đầu chưa biết máy TSA nào đóng dấu: xin thử một token trên dữ liệu ngẫu nhiên, không được thì bỏ qua
        private async Task ProbeTimestampCertificateAsync(CancellationToken cancellationToken)
        {
            if (!_timestampCertificates.IsEmpty)
            {
                return;
            }

            await _probeGate.WaitAsync(cancellationToken);
            try
            {
                if (_timestampCertificates.IsEmpty)
                {
                    ReadTimestampCertificate(await _timestampExternal.RequestTokenAsync(RandomNumberGenerator.GetBytes(PdfSigningConst.TIMESTAMP_PROBE_BYTES), cancellationToken));
                }
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning(ex, $"{nameof(ProbeTimestampCertificateAsync)}, không xin được dấu thời gian thử");
            }
            finally
            {
                _probeGate.Release();
            }
        }

        private X509Certificate2? ReadTimestampCertificate(byte[] timestampToken)
        {
            if (!Rfc3161TimestampToken.TryDecode(timestampToken, out var token, out _)
                || token!.AsSignedCms().SignerInfos[0].Certificate is not { } certificate
                || !_certificateValidatorExternal.IsTrusted(certificate, token.TokenInfo.Timestamp.UtcDateTime))
            {
                return null;
            }
            _timestampCertificates[certificate.Thumbprint] = certificate.RawData;
            return certificate;
        }

        private async Task TryAddTimestampAuthorityAsync(DssEvidenceDto evidence, X509Certificate2 certificate, DateTime atUtc, DateTime notBeforeUtc, CancellationToken cancellationToken)
        {
            try
            {
                var tsaEvidence = new DssEvidenceDto();
                var tsaChain = _certificateValidatorExternal.BuildTrustedChain(certificate, atUtc, true);
                try
                {
                    await AddChainAsync(tsaEvidence, tsaChain, notBeforeUtc, cancellationToken);
                }
                finally
                {
                    tsaChain.ForEach(item => item.Dispose());
                }
                tsaEvidence.Certificates.ForEach(item => AddOnce(evidence.Certificates, item));
                tsaEvidence.Ocsps.ForEach(item => AddOnce(evidence.Ocsps, item));
                tsaEvidence.Crls.ForEach(item => AddOnce(evidence.Crls, item));
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning(ex, $"{nameof(TryAddTimestampAuthorityAsync)}, không gom được bằng chứng của chứng thư TSA");
            }
        }

        // Chứng thư cả chuỗi, OCSP của từng chứng thư dưới Root, CRL của Root nếu tải được
        private async Task AddChainAsync(DssEvidenceDto evidence, List<X509Certificate2> chain, DateTime notBeforeUtc, CancellationToken cancellationToken, bool isSigner = false)
        {
            chain.ForEach(certificate => AddOnce(evidence.Certificates, certificate.RawData));
            for (var index = 0; index < chain.Count - 1; index++)
            {
                var result = await GetOcspAsync(chain[index], chain.Skip(index + 1).ToList(), notBeforeUtc, cancellationToken);
                AddOnce(evidence.Ocsps, result.ResponseBytes);
                if (isSigner && index == 0)
                {
                    evidence.SignerOcspProducedAtUtc = result.ProducedAtUtc;
                }
            }

            if (chain.Count >= 2)
            {
                try
                {
                    AddOnce(evidence.Crls, (await GetCrlAsync(chain[^2], chain[^1], cancellationToken)).Bytes);
                }
                catch (UserFriendlyException ex)
                {
                    _logger.LogWarning(ex, $"{nameof(AddChainAsync)}, không nhúng được CRL của {chain[^1].Subject}");
                }
            }
        }

        // OCSP dùng chung giữa các file: chỉ dùng bản được yêu cầu sau lúc file nhận token TSA, không thì hỏi lại; các file đến cùng lúc chờ chung một lần hỏi
        private async Task<RevocationResultDto> GetOcspAsync(X509Certificate2 certificate, List<X509Certificate2> issuers, DateTime notBeforeUtc, CancellationToken cancellationToken)
        {
            var slot = _ocspSlots.GetOrAdd(certificate.Thumbprint, _ => new Slot<RevocationResultDto>());
            if (slot.Current is { } cached && cached.RequestedUtc >= notBeforeUtc)
            {
                return cached.Value;
            }

            await slot.Gate.WaitAsync(cancellationToken);
            try
            {
                if (slot.Current is { } shared && shared.RequestedUtc >= notBeforeUtc)
                {
                    return shared.Value;
                }

                var requestedUtc = _timeProvider.GetUtcNow().UtcDateTime;
                var result = await _revocationExternal.CheckAsync(certificate, issuers, cancellationToken);
                slot.Current = new Entry<RevocationResultDto>(result, requestedUtc);
                return result;
            }
            finally
            {
                slot.Gate.Release();
            }
        }

        // CRL dùng lại tới khi hết hạn (nextUpdate)
        private async Task<CrlResultDto> GetCrlAsync(X509Certificate2 certificate, X509Certificate2 issuer, CancellationToken cancellationToken)
        {
            var slot = _crlSlots.GetOrAdd(certificate.Thumbprint, _ => new Slot<CrlResultDto>());
            if (slot.Current is { } cached && cached.Value.NextUpdateUtc > _timeProvider.GetUtcNow().UtcDateTime)
            {
                return cached.Value;
            }

            await slot.Gate.WaitAsync(cancellationToken);
            try
            {
                if (slot.Current is { } shared && shared.Value.NextUpdateUtc > _timeProvider.GetUtcNow().UtcDateTime)
                {
                    return shared.Value;
                }

                var requestedUtc = _timeProvider.GetUtcNow().UtcDateTime;
                var result = await _revocationExternal.FetchCrlAsync(certificate, issuer, cancellationToken);
                slot.Current = new Entry<CrlResultDto>(result, requestedUtc);
                return result;
            }
            finally
            {
                slot.Gate.Release();
            }
        }

        private static void AddOnce(List<byte[]> items, byte[] item)
        {
            if (!items.Any(existing => existing.AsSpan().SequenceEqual(item)))
            {
                items.Add(item);
            }
        }
    }
}
