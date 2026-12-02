using Microsoft.Extensions.Logging;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.applications.Base.Interfaces.External.DigitalSignature;
using sh.be.shared.HttpRequest.Exception;
using System.Collections.Concurrent;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.infrastructure.external.DigitalSignature.Implements
{
    public class SigningEvidenceExternal : ISigningEvidenceExternal
    {
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly IRevocationExternal _revocationExternal;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<SigningEvidenceExternal> _logger;
        private readonly ConcurrentDictionary<string, Slot<RevocationResultDto>> _ocspSlots = new();
        private readonly ConcurrentDictionary<string, Slot<CrlResultDto>> _crlSlots = new();

        public SigningEvidenceExternal(ICertificateValidatorExternal certificateValidatorExternal, IRevocationExternal revocationExternal, TimeProvider timeProvider,
            ILogger<SigningEvidenceExternal> logger)
        {
            _certificateValidatorExternal = certificateValidatorExternal;
            _revocationExternal = revocationExternal;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        private record Entry<T>(T Value, DateTime RequestedUtc);

        private class Slot<T> where T : class
        {
            public SemaphoreSlim Gate { get; } = new(1, 1);
            public volatile Entry<T>? Current;
        }

        // Gom bằng chứng nhúng DSS cho một file đã có token TSA: chuỗi người ký là bắt buộc (lỗi thì ném 637), CRL Root và chuỗi TSA là bổ sung
        public async Task<DssEvidenceDto> CollectAsync(X509Certificate2 signer, byte[] timestampToken, DateTime timestampReceivedUtc, CancellationToken cancellationToken)
        {
            var evidence = new DssEvidenceDto();
            var signerChain = _certificateValidatorExternal.BuildTrustedChain(signer, timestampReceivedUtc, true);
            try
            {
                await AddChainAsync(evidence, signerChain, timestampReceivedUtc, cancellationToken, true);
            }
            finally
            {
                signerChain.ForEach(certificate => certificate.Dispose());
            }

            try
            {
                if (Rfc3161TimestampToken.TryDecode(timestampToken, out var token, out _)
                    && token!.AsSignedCms().SignerInfos[0].Certificate is { } tsaCertificate
                    && _certificateValidatorExternal.IsTrusted(tsaCertificate, token.TokenInfo.Timestamp.UtcDateTime))
                {
                    var tsaEvidence = new DssEvidenceDto();
                    var tsaChain = _certificateValidatorExternal.BuildTrustedChain(tsaCertificate, token.TokenInfo.Timestamp.UtcDateTime, true);
                    try
                    {
                        await AddChainAsync(tsaEvidence, tsaChain, timestampReceivedUtc, cancellationToken);
                    }
                    finally
                    {
                        tsaChain.ForEach(certificate => certificate.Dispose());
                    }
                    tsaEvidence.Certificates.ForEach(item => AddOnce(evidence.Certificates, item));
                    tsaEvidence.Ocsps.ForEach(item => AddOnce(evidence.Ocsps, item));
                    tsaEvidence.Crls.ForEach(item => AddOnce(evidence.Crls, item));
                }
            }
            catch (UserFriendlyException ex)
            {
                _logger.LogWarning(ex, $"{nameof(CollectAsync)}, không gom được bằng chứng của chứng thư TSA");
            }
            return evidence;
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
