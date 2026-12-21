using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.X509;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.infrastructure.external.DigitalSignature.Base;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    public class SignatureValidatorExternal : ISignatureValidatorExternal
    {
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly IRevocationExternal _revocationExternal;
        private readonly DigitalSignatureSettings _settings;
        private readonly ILogger<SignatureValidatorExternal> _logger;

        public SignatureValidatorExternal(ICertificateValidatorExternal certificateValidatorExternal, IRevocationExternal revocationExternal, IOptions<DigitalSignatureSettings> settings,
            ILogger<SignatureValidatorExternal> logger)
        {
            _certificateValidatorExternal = certificateValidatorExternal;
            _revocationExternal = revocationExternal;
            _settings = settings.Value;
            _logger = logger;
        }

        // Kiểm từng chữ ký của PDF theo năm điều kiện (toàn vẹn, người ký, thời điểm, hiệu lực lúc ký, chuỗi tin cậy); online thì hỏi OCSP khi file chưa nhúng bằng chứng
        public async Task<List<SignatureReportDto>> ValidateAsync(byte[] pdf, bool online, bool lastOnly, CancellationToken cancellationToken)
        {
            var all = PdfSignatureReader.ReadAll(pdf);
            var signatures = all.Where(s => s.SubFilter != SignatureValidationConst.SUB_FILTER_DOCUMENT_TIMESTAMP).ToList();
            // Dấu thời gian lưu trữ hợp lệ: token đóng đúng lên hash hai đoạn ByteRange, máy TSA về Root ghim tại giờ đóng dấu
            var documentTimestamps = new List<(long SignedEnd, DateTime TimeUtc, DateTime TsaNotAfterUtc)>();
            foreach (var item in all.Where(s => s.SubFilter == SignatureValidationConst.SUB_FILTER_DOCUMENT_TIMESTAMP && s.IsRangeValid))
            {
                if (Rfc3161TimestampToken.TryDecode(item.Cms, out var documentToken, out _)
                    && documentToken!.VerifySignatureForHash(SHA256.HashData(PdfSignatureReader.ReadSignedContent(pdf, item)), HashAlgorithmName.SHA256, out var documentTsa, null)
                    && documentTsa != null && _certificateValidatorExternal.IsTrusted(documentTsa, documentToken.TokenInfo.Timestamp.UtcDateTime))
                {
                    documentTimestamps.Add((item.SignedEnd, documentToken.TokenInfo.Timestamp.UtcDateTime, documentTsa.NotAfter.ToUniversalTime()));
                }
            }
            if (lastOnly)
            {
                signatures = signatures.TakeLast(1).ToList();
            }
            var dss = signatures.Count > 0 ? PdfSignatureReader.ReadDss(pdf) : new PdfDss();
            var skew = TimeSpan.FromMinutes(_settings.Revocation.ClockSkewMinutes);
            var reports = new List<SignatureReportDto>();

            foreach (var signature in signatures)
            {
                var report = new SignatureReportDto { Index = signature.Index, SubFilter = signature.SubFilter, ClaimedSignedAt = signature.ClaimedSignedAt, PadesLevel = SignatureValidationConst.PADES_B_B };
                // Dấu thời gian lưu trữ nối sau chữ ký thì phủ chữ ký đó
                var covering = documentTimestamps.Where(t => t.SignedEnd > signature.SignedEnd).ToList();
                SignatureConditionDto Condition(int code, int status, string message)
                {
                    var condition = new SignatureConditionDto { Code = code, Status = status, Message = message };
                    report.Conditions.Add(condition);
                    return condition;
                }

                SignedCms? signedCms = null;
                if (signature.IsRangeValid)
                {
                    try
                    {
                        signedCms = new SignedCms(new ContentInfo(PdfSignatureReader.ReadSignedContent(pdf, signature)), true);
                        signedCms.Decode(signature.Cms);
                    }
                    catch (CryptographicException ex)
                    {
                        _logger.LogWarning(ex, $"{nameof(ValidateAsync)}, index={signature.Index}");
                        signedCms = null;
                    }
                }
                if (signedCms == null || signedCms.SignerInfos.Count == 0)
                {
                    Condition(SignatureValidationConst.CONDITION_INTEGRITY, SignatureValidationConst.STATUS_FAIL, signature.IsRangeValid ? SignatureValidationConst.MESSAGE_CMS_UNREADABLE : SignatureValidationConst.MESSAGE_RANGE_INVALID);
                    SignatureValidationConst.CONDITIONS.Where(code => code != SignatureValidationConst.CONDITION_INTEGRITY)
                        .ToList().ForEach(code => Condition(code, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_CMS_UNREADABLE));
                    report.Conclusion = SignatureValidationConst.CONCLUSION_INVALID;
                    reports.Add(report);
                    continue;
                }

                var signerInfo = signedCms.SignerInfos[0];
                var signedAttributes = signerInfo.SignedAttributes.Cast<CryptographicAttributeObject>().ToList();
                report.SigningTimeAttributePresent = signedAttributes.Any(a => a.Oid.Value == PdfSigningConst.OID_SIGNING_TIME);

                // 1. Toàn vẹn: hash hai đoạn ByteRange khớp messageDigest, phần nối sau chữ ký chỉ là DSS / dấu thời gian / chữ ký tiếp theo
                using var incrementalHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                incrementalHash.AppendData(pdf, 0, (int)signature.ByteRange[1]);
                incrementalHash.AppendData(pdf, (int)signature.ByteRange[2], (int)signature.ByteRange[3]);
                var digestAttribute = signedAttributes.FirstOrDefault(a => a.Oid.Value == PdfSigningConst.OID_MESSAGE_DIGEST)?.Values.Cast<AsnEncodedData>().FirstOrDefault();
                var messageDigest = digestAttribute == null ? null : new AsnReader(digestAttribute.RawData, AsnEncodingRules.DER).ReadOctetString();
                var appended = PdfSignatureReader.ClassifyAppended(pdf, signature.SignedEnd);
                if (messageDigest == null || !incrementalHash.GetHashAndReset().AsSpan().SequenceEqual(messageDigest))
                {
                    Condition(SignatureValidationConst.CONDITION_INTEGRITY, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_DIGEST_MISMATCH);
                }
                else if (appended.HasUnclassified)
                {
                    Condition(SignatureValidationConst.CONDITION_INTEGRITY, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_APPENDED_UNKNOWN);
                }
                else
                {
                    Condition(SignatureValidationConst.CONDITION_INTEGRITY, SignatureValidationConst.STATUS_PASS,
                        signature.CoversWholeFile ? SignatureValidationConst.MESSAGE_INTACT : SignatureValidationConst.MESSAGE_APPENDED_KNOWN);
                }

                // 2. Người ký: chữ ký đúng khoá của chứng thư, signing-certificate-v2 khớp, chứng thư có quyền ký
                var signerCertificate = signerInfo.Certificate;
                if (signerCertificate == null)
                {
                    Condition(SignatureValidationConst.CONDITION_SIGNER, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_SIGNER_MISSING_CERTIFICATE);
                }
                else
                {
                    report.SignerName = signerCertificate.GetNameInfo(X509NameType.SimpleName, false);
                    report.SignerOrganization = CertificateNameReader.ReadOrganization(signerCertificate);
                    report.SerialNumber = signerCertificate.SerialNumber;
                    report.Issuer = signerCertificate.Issuer;
                    report.CertificateNotAfterUtc = signerCertificate.NotAfter.ToUniversalTime();
                    report.KeyBits = signerCertificate.GetRSAPublicKey()?.KeySize;
                    var signingCertificate = signedAttributes.FirstOrDefault(a => a.Oid.Value == PdfSigningConst.OID_SIGNING_CERTIFICATE_V2)?.Values.Cast<AsnEncodedData>().FirstOrDefault();
                    var certificateHash = signingCertificate == null ? null : ReadSigningCertificateHash(signingCertificate.RawData);
                    var keyUsage = signerCertificate.Extensions.OfType<X509KeyUsageExtension>().FirstOrDefault();
                    try
                    {
                        signerInfo.CheckSignature(true);
                        if (certificateHash == null || !certificateHash.AsSpan().SequenceEqual(SHA256.HashData(signerCertificate.RawData)))
                        {
                            Condition(SignatureValidationConst.CONDITION_SIGNER, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_SIGNING_CERTIFICATE_MISMATCH);
                        }
                        else if (keyUsage != null && !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.DigitalSignature) && !keyUsage.KeyUsages.HasFlag(X509KeyUsageFlags.NonRepudiation))
                        {
                            Condition(SignatureValidationConst.CONDITION_SIGNER, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_KEY_USAGE);
                        }
                        else
                        {
                            Condition(SignatureValidationConst.CONDITION_SIGNER, SignatureValidationConst.STATUS_PASS, SignatureValidationConst.MESSAGE_SIGNER_OK);
                        }
                    }
                    catch (CryptographicException)
                    {
                        Condition(SignatureValidationConst.CONDITION_SIGNER, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_SIGNATURE_BAD);
                    }
                    if (report.KeyBits < RevocationConst.MIN_RSA_KEY_BITS)
                    {
                        report.Warnings.Add(string.Format(RevocationConst.WEAK_KEY_WARNING, signerCertificate.Subject, report.KeyBits, RevocationConst.MIN_RSA_KEY_BITS));
                    }
                }

                // 3. Thời điểm: token TSA đóng đúng lên chữ ký, chữ ký TSA đúng, chứng thư TSA về Root ghim
                var tokenAttribute = signerInfo.UnsignedAttributes.Cast<CryptographicAttributeObject>().FirstOrDefault(a => a.Oid.Value == SignatureValidationConst.OID_TIMESTAMP_TOKEN_ATTRIBUTE)
                    ?.Values.Cast<AsnEncodedData>().FirstOrDefault();
                DateTime? signedAtUtc = null;
                if (tokenAttribute == null && covering.Count > 0)
                {
                    // Không có dấu thời gian riêng: thời điểm chứng minh được là dấu thời gian lưu trữ sớm nhất phủ chữ ký
                    signedAtUtc = covering.Min(t => t.TimeUtc);
                    report.TimestampUtc = signedAtUtc;
                    report.PadesLevel = SignatureValidationConst.PADES_B_T;
                    Condition(SignatureValidationConst.CONDITION_TIME, SignatureValidationConst.STATUS_PASS, string.Format(SignatureValidationConst.MESSAGE_ARCHIVE_TIMESTAMP_OK, signedAtUtc));
                }
                else if (tokenAttribute == null)
                {
                    Condition(SignatureValidationConst.CONDITION_TIME, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_TIMESTAMP_MISSING);
                }
                else if (!Rfc3161TimestampToken.TryDecode(tokenAttribute.RawData, out var token, out _))
                {
                    Condition(SignatureValidationConst.CONDITION_TIME, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_TIMESTAMP_UNREADABLE);
                }
                else if (!token!.VerifySignatureForSignerInfo(signerInfo, out var tsaCertificate) || tsaCertificate == null)
                {
                    Condition(SignatureValidationConst.CONDITION_TIME, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_TIMESTAMP_MISMATCH);
                }
                else if (!_certificateValidatorExternal.IsTrusted(tsaCertificate, token.TokenInfo.Timestamp.UtcDateTime))
                {
                    Condition(SignatureValidationConst.CONDITION_TIME, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_TIMESTAMP_UNTRUSTED);
                }
                else
                {
                    signedAtUtc = token.TokenInfo.Timestamp.UtcDateTime;
                    report.TimestampUtc = signedAtUtc;
                    report.ProtectedUntilUtc = tsaCertificate.NotAfter.ToUniversalTime();
                    report.PadesLevel = SignatureValidationConst.PADES_B_T;
                    Condition(SignatureValidationConst.CONDITION_TIME, SignatureValidationConst.STATUS_PASS, string.Format(SignatureValidationConst.MESSAGE_TIMESTAMP_OK, signedAtUtc));
                }

                // 5 trước 4 vì hiệu lực lúc ký cần chuỗi đã dựng được tại giờ TSA
                List<X509Certificate2>? chain = null;
                SignatureConditionDto chainCondition;
                if (signerCertificate == null)
                {
                    chainCondition = Condition(SignatureValidationConst.CONDITION_CHAIN, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_SIGNER_MISSING_CERTIFICATE);
                }
                else if (_certificateValidatorExternal.IsTrusted(signerCertificate, signedAtUtc ?? DateTime.UtcNow))
                {
                    chain = _certificateValidatorExternal.BuildTrustedChain(signerCertificate, signedAtUtc ?? DateTime.UtcNow, true);
                    chainCondition = Condition(SignatureValidationConst.CONDITION_CHAIN, signedAtUtc == null ? SignatureValidationConst.STATUS_UNKNOWN : SignatureValidationConst.STATUS_PASS,
                        signedAtUtc == null ? SignatureValidationConst.MESSAGE_TIMESTAMP_MISSING : SignatureValidationConst.MESSAGE_CHAIN_OK);
                }
                else
                {
                    chainCondition = Condition(SignatureValidationConst.CONDITION_CHAIN, SignatureValidationConst.STATUS_FAIL, SignatureValidationConst.MESSAGE_CHAIN_FAIL);
                }

                // 4. Hiệu lực lúc ký: mọi chứng thư còn hạn tại giờ TSA, trạng thái thu hồi lấy từ DSS (phản hồi mới hơn giờ ký), thiếu thì hỏi OCSP khi online
                var validityIndex = report.Conditions.Count;
                if (signedAtUtc == null)
                {
                    Condition(SignatureValidationConst.CONDITION_VALIDITY, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_VALIDITY_NO_TIME);
                }
                else if (chain == null || chainCondition.Status != SignatureValidationConst.STATUS_PASS)
                {
                    Condition(SignatureValidationConst.CONDITION_VALIDITY, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_VALIDITY_UNTRUSTED_CHAIN);
                }
                else
                {
                    var failure = chain.Take(chain.Count - 1).FirstOrDefault(c => signedAtUtc < c.NotBefore.ToUniversalTime() || signedAtUtc > c.NotAfter.ToUniversalTime());
                    if (failure != null)
                    {
                        Condition(SignatureValidationConst.CONDITION_VALIDITY, SignatureValidationConst.STATUS_FAIL, string.Format(SignatureValidationConst.MESSAGE_VALIDITY_EXPIRED, failure.Subject));
                    }
                    else
                    {
                        var parser = new X509CertificateParser();
                        var dssResponses = dss.Ocsps.Select(bytes =>
                        {
                            try
                            {
                                return new OcspResp(bytes).GetResponseObject() as BasicOcspResp;
                            }
                            catch (Exception)
                            {
                                return null;
                            }
                        }).OfType<BasicOcspResp>().SelectMany(r => r.Responses).ToList();
                        var statuses = new List<int>();
                        for (var index = 0; index < chain.Count - 1; index++)
                        {
                            var subject = parser.ReadCertificate(chain[index].RawData);
                            var issuer = parser.ReadCertificate(chain[index + 1].RawData);
                            var single = dssResponses.FirstOrDefault(r => r.GetCertID().SerialNumber.Equals(subject.SerialNumber) && r.GetCertID().MatchesIssuer(issuer)
                                && DateTime.SpecifyKind(r.ThisUpdate, DateTimeKind.Utc) >= signedAtUtc - skew);
                            if (single == null)
                            {
                                statuses.Add(SignatureValidationConst.STATUS_UNKNOWN);
                            }
                            else if (single.GetCertStatus() is RevokedStatus revoked)
                            {
                                var revokedAt = DateTime.SpecifyKind(revoked.RevocationTime, DateTimeKind.Utc);
                                if (revokedAt <= signedAtUtc)
                                {
                                    Condition(SignatureValidationConst.CONDITION_VALIDITY, SignatureValidationConst.STATUS_FAIL, string.Format(SignatureValidationConst.MESSAGE_VALIDITY_REVOKED, chain[index].Subject));
                                    statuses.Clear();
                                    break;
                                }
                                report.Warnings.Add(string.Format(SignatureValidationConst.WARNING_REVOKED_AFTER_SIGNING, chain[index].Subject));
                                statuses.Add(SignatureValidationConst.STATUS_PASS);
                            }
                            else
                            {
                                statuses.Add(single.GetCertStatus() == null ? SignatureValidationConst.STATUS_PASS : SignatureValidationConst.STATUS_UNKNOWN);
                            }
                        }

                        if (report.Conditions.Count == validityIndex && statuses.All(s => s == SignatureValidationConst.STATUS_PASS) && statuses.Count > 0)
                        {
                            report.PadesLevel = SignatureValidationConst.PADES_B_LT;
                            Condition(SignatureValidationConst.CONDITION_VALIDITY, SignatureValidationConst.STATUS_PASS, SignatureValidationConst.MESSAGE_VALIDITY_OK_DSS);
                        }
                        else if (report.Conditions.Count == validityIndex && online)
                        {
                            try
                            {
                                var result = await _revocationExternal.CheckAsync(chain[0], chain.Skip(1).ToList(), cancellationToken);
                                Condition(SignatureValidationConst.CONDITION_VALIDITY, result.Status switch
                                {
                                    RevocationConst.RESULT_GOOD => SignatureValidationConst.STATUS_PASS,
                                    RevocationConst.RESULT_REVOKED => SignatureValidationConst.STATUS_FAIL,
                                    _ => SignatureValidationConst.STATUS_UNKNOWN,
                                }, result.Status switch
                                {
                                    RevocationConst.RESULT_GOOD => SignatureValidationConst.MESSAGE_VALIDITY_OK_ONLINE,
                                    RevocationConst.RESULT_REVOKED => string.Format(SignatureValidationConst.MESSAGE_VALIDITY_REVOKED, chain[0].Subject),
                                    _ => SignatureValidationConst.MESSAGE_VALIDITY_ONLINE_FAILED,
                                });
                            }
                            catch (UserFriendlyException)
                            {
                                Condition(SignatureValidationConst.CONDITION_VALIDITY, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_VALIDITY_ONLINE_FAILED);
                            }
                        }
                        else if (report.Conditions.Count == validityIndex)
                        {
                            Condition(SignatureValidationConst.CONDITION_VALIDITY, SignatureValidationConst.STATUS_UNKNOWN, SignatureValidationConst.MESSAGE_VALIDITY_NO_EVIDENCE);
                        }
                    }
                }

                if (covering.Count > 0)
                {
                    var latest = covering.Max(t => t.TsaNotAfterUtc);
                    report.ProtectedUntilUtc = report.ProtectedUntilUtc > latest ? report.ProtectedUntilUtc : latest;
                    if (report.PadesLevel == SignatureValidationConst.PADES_B_LT)
                    {
                        report.PadesLevel = SignatureValidationConst.PADES_B_LTA;
                    }
                }
                report.Conditions = report.Conditions.OrderBy(c => c.Code).ToList();
                report.Conclusion = report.Conditions.Any(c => c.Status == SignatureValidationConst.STATUS_FAIL) ? SignatureValidationConst.CONCLUSION_INVALID
                    : report.Conditions.Any(c => c.Status == SignatureValidationConst.STATUS_UNKNOWN) ? SignatureValidationConst.CONCLUSION_UNKNOWN
                    : SignatureValidationConst.CONCLUSION_VALID;
                reports.Add(report);
            }
            return reports;

            static byte[]? ReadSigningCertificateHash(byte[] rawData)
            {
                try
                {
                    var certificateId = new AsnReader(rawData, AsnEncodingRules.DER).ReadSequence().ReadSequence().ReadSequence();
                    if (certificateId.PeekTag().HasSameClassAndValue(Asn1Tag.Sequence) && certificateId.ReadSequence().ReadObjectIdentifier() != SignatureValidationConst.OID_SHA256)
                    {
                        return null;
                    }
                    return certificateId.ReadOctetString();
                }
                catch (AsnContentException)
                {
                    return null;
                }
            }
        }
    }
}
