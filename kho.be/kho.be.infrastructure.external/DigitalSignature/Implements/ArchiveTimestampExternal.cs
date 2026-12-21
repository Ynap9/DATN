using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.shared.Constants.DigitalSignature;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    // Gia hạn bảo vệ chữ ký lưu trữ theo PAdES B-LTA: không ký đè, nối /DSS bằng chứng của mọi chữ ký và dấu thời gian cũ rồi đóng một dấu
    // thời gian tài liệu phủ cả file. Chữ ký được xét theo thời điểm ký nên chứng thư hết hạn về sau không làm mất giá trị
    public class ArchiveTimestampExternal : IArchiveTimestampExternal
    {
        private readonly IPdfSignerExternal _pdfSignerExternal;
        private readonly ISigningEvidenceExternal _signingEvidenceExternal;
        private readonly ITimestampExternal _timestampExternal;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<ArchiveTimestampExternal> _logger;

        public ArchiveTimestampExternal(IPdfSignerExternal pdfSignerExternal, ISigningEvidenceExternal signingEvidenceExternal, ITimestampExternal timestampExternal,
            TimeProvider timeProvider, ILogger<ArchiveTimestampExternal> logger)
        {
            _pdfSignerExternal = pdfSignerExternal;
            _signingEvidenceExternal = signingEvidenceExternal;
            _timestampExternal = timestampExternal;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        public async Task<byte[]> ApplyAsync(byte[] pdf, CancellationToken cancellationToken)
        {
            var evidence = new DssEvidenceDto();
            foreach (var signature in PdfSignatureReader.ReadAll(pdf).Where(s => s.IsRangeValid))
            {
                // Chữ ký thì người ký là chủ chứng thư trong CMS và token nằm ở thuộc tính không ký; dấu thời gian tài liệu thì chính token là CMS
                try
                {
                    X509Certificate2 certificate;
                    byte[] token;
                    DateTime atUtc;
                    if (signature.SubFilter == SignatureValidationConst.SUB_FILTER_DOCUMENT_TIMESTAMP)
                    {
                        if (!Rfc3161TimestampToken.TryDecode(signature.Cms, out var documentToken, out _)
                            || documentToken!.AsSignedCms().SignerInfos[0].Certificate is not { } tsaCertificate)
                        {
                            continue;
                        }
                        (certificate, token, atUtc) = (tsaCertificate, signature.Cms, documentToken.TokenInfo.Timestamp.UtcDateTime);
                    }
                    else
                    {
                        var signedCms = new SignedCms(new ContentInfo([]), true);
                        signedCms.Decode(signature.Cms);
                        var signerInfo = signedCms.SignerInfos[0];
                        if (signerInfo.Certificate is not { } signer)
                        {
                            continue;
                        }
                        token = signerInfo.UnsignedAttributes.Cast<CryptographicAttributeObject>()
                            .FirstOrDefault(a => a.Oid.Value == SignatureValidationConst.OID_TIMESTAMP_TOKEN_ATTRIBUTE)
                            ?.Values.Cast<AsnEncodedData>().FirstOrDefault()?.RawData ?? [];
                        certificate = signer;
                        atUtc = Rfc3161TimestampToken.TryDecode(token, out var signatureToken, out _)
                            ? signatureToken!.TokenInfo.Timestamp.UtcDateTime
                            : _timeProvider.GetUtcNow().UtcDateTime;
                    }
                    var collected = await _signingEvidenceExternal.CollectAsync(certificate, token, atUtc, cancellationToken);
                    foreach (var (target, source) in new[] { (evidence.Certificates, collected.Certificates), (evidence.Ocsps, collected.Ocsps), (evidence.Crls, collected.Crls) })
                    {
                        target.AddRange(source.Where(item => !target.Any(existing => existing.AsSpan().SequenceEqual(item))));
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Chứng thư đã hết hạn lâu, máy OCSP không còn trả lời: vẫn đóng dấu để chứng minh chữ ký đã có từ trước thời điểm này
                    _logger.LogWarning(ex, $"{nameof(ApplyAsync)}, không gom được bằng chứng cho chữ ký index={signature.Index}");
                }
            }

            var hasEvidence = evidence.Certificates.Count > 0 || evidence.Ocsps.Count > 0 || evidence.Crls.Count > 0;
            var prepared = _pdfSignerExternal.PrepareDocumentTimestamp(pdf, hasEvidence ? evidence : null);
            var documentTimestamp = await _timestampExternal.RequestTokenForHashAsync(prepared.ContentHash, cancellationToken);
            return _pdfSignerExternal.CompleteDocumentTimestamp(prepared, documentTimestamp);
        }
    }
}
