using Microsoft.Extensions.Logging;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.Constants.Packaging;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    // Niêm phong nhiều tệp bằng một dấu thời gian (RFC 4998): cây mã băm gộp mọi tệp về một gốc, dấu thời gian đóng lên gốc,
    // mỗi tệp có một bản ghi chứa nhánh đi từ mã băm của nó tới gốc nên kiểm được riêng từng tệp
    public class PackageSealExternal : IPackageSealExternal
    {
        private readonly ITimestampExternal _timestampExternal;
        private readonly ICertificateValidatorExternal _certificateValidatorExternal;
        private readonly ILogger<PackageSealExternal> _logger;

        public PackageSealExternal(ITimestampExternal timestampExternal, ICertificateValidatorExternal certificateValidatorExternal, ILogger<PackageSealExternal> logger)
        {
            _timestampExternal = timestampExternal;
            _certificateValidatorExternal = certificateValidatorExternal;
            _logger = logger;
        }

        // Dựng cây mã băm, xin một dấu thời gian cho gốc cây rồi đóng thành hồ sơ bằng chứng
        public async Task<PackageSealDto> CreateAsync(List<string> sha256s, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(CreateAsync)}, fileCount={sha256s.Count}");
            var leaves = sha256s.Distinct(StringComparer.OrdinalIgnoreCase).Select(Convert.FromHexString).ToList();
            var branches = leaves.Select(_ => new List<byte[]>()).ToList();
            // Mỗi vòng ghép từng cặp nút cạnh nhau; nút lẻ cuối hàng đi thẳng lên vòng sau
            var nodes = leaves.Select((hash, index) => (Hash: hash, Leaves: new List<int> { index })).ToList();
            while (nodes.Count > 1)
            {
                var parents = new List<(byte[] Hash, List<int> Leaves)>();
                foreach (var pair in nodes.Chunk(2))
                {
                    if (pair.Length == 1)
                    {
                        parents.Add(pair[0]);
                        continue;
                    }
                    pair[0].Leaves.ForEach(leaf => branches[leaf].Add(pair[1].Hash));
                    pair[1].Leaves.ForEach(leaf => branches[leaf].Add(pair[0].Hash));
                    parents.Add((HashPair(pair[0].Hash, pair[1].Hash), [.. pair[0].Leaves, .. pair[1].Leaves]));
                }
                nodes = parents;
            }
            var root = nodes[0].Hash;
            var token = await _timestampExternal.RequestTokenForHashAsync(root, cancellationToken);
            var sealedDate = _timestampExternal.ReadTimeUtc(token) ?? throw new CryptographicException(PackageSealConst.TIMESTAMP_UNREADABLE_MESSAGE);

            var writer = new AsnWriter(AsnEncodingRules.DER);
            using (writer.PushSequence())
            {
                WriteRoot(writer, root);
                using (writer.PushSequence())
                {
                    for (var index = 0; index < leaves.Count; index++)
                    {
                        using (writer.PushSequence())
                        {
                            writer.WriteInteger(PackageSealConst.EVIDENCE_RECORD_VERSION);
                            using (writer.PushSequence())
                            using (writer.PushSequence())
                            {
                                writer.WriteObjectIdentifier(PackageSealConst.OID_SHA256);
                            }
                            // Chuỗi gia hạn → một lần đóng → một dấu thời gian
                            using (writer.PushSequence())
                            using (writer.PushSequence())
                            using (writer.PushSequence())
                            {
                                using (writer.PushSequence(new Asn1Tag(TagClass.ContextSpecific, PackageSealConst.TAG_DIGEST_ALGORITHM)))
                                {
                                    writer.WriteObjectIdentifier(PackageSealConst.OID_SHA256);
                                }
                                using (writer.PushSequence(new Asn1Tag(TagClass.ContextSpecific, PackageSealConst.TAG_REDUCED_HASHTREE)))
                                {
                                    foreach (var hash in branches[index].Prepend(leaves[index]))
                                    {
                                        using (writer.PushSequence())
                                        {
                                            writer.WriteOctetString(hash);
                                        }
                                    }
                                }
                                writer.WriteEncodedValue(token);
                            }
                        }
                    }
                }
                using (writer.PushSequence())
                {
                    WriteRoot(writer, root);
                }
            }
            return new PackageSealDto
            {
                Evidence = Convert.ToBase64String(writer.Encode()),
                SealedDate = new DateTimeOffset(sealedDate).ToOffset(PackageBuildConst.VIETNAM_OFFSET).DateTime,
            };
        }

        // Đi lại từng nhánh tới gốc, chỉ nhận tệp có gốc đúng bằng mã băm mà dấu thời gian đã đóng; máy đóng dấu phải do CA tin cậy cấp
        public HashSet<string> FindSealedHashes(string evidence)
        {
            var sealedHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var envelope = new AsnReader(Convert.FromBase64String(evidence), AsnEncodingRules.BER).ReadSequence();
                envelope.ReadEncodedValue();
                var records = envelope.ReadSequence();
                // Mọi bản ghi dùng chung một dấu thời gian nên chỉ kiểm chữ ký của dấu khi gặp dấu mới
                byte[]? checkedToken = null;
                byte[]? timestampedHash = null;
                while (records.HasData)
                {
                    var record = records.ReadSequence();
                    record.ReadInteger();
                    record.ReadSequence();
                    var timestamp = record.ReadSequence().ReadSequence().ReadSequence();
                    foreach (var tagNumber in new[] { PackageSealConst.TAG_DIGEST_ALGORITHM, PackageSealConst.TAG_ATTRIBUTES })
                    {
                        if (timestamp.PeekTag().HasSameClassAndValue(new Asn1Tag(TagClass.ContextSpecific, tagNumber)))
                        {
                            timestamp.ReadEncodedValue();
                        }
                    }
                    var groups = timestamp.ReadSequence(new Asn1Tag(TagClass.ContextSpecific, PackageSealConst.TAG_REDUCED_HASHTREE));
                    var leaf = groups.ReadSequence().ReadOctetString();
                    var current = leaf;
                    while (groups.HasData)
                    {
                        current = HashPair(current, groups.ReadSequence().ReadOctetString());
                    }
                    var token = timestamp.ReadEncodedValue().ToArray();
                    if (checkedToken == null || !token.AsSpan().SequenceEqual(checkedToken))
                    {
                        checkedToken = token;
                        timestampedHash = Rfc3161TimestampToken.TryDecode(token, out var decoded, out _)
                            && decoded!.VerifySignatureForHash(decoded.TokenInfo.GetMessageHash().Span, HashAlgorithmName.SHA256, out var certificate)
                            && _certificateValidatorExternal.IsTrusted(certificate!, decoded.TokenInfo.Timestamp.UtcDateTime)
                                ? decoded.TokenInfo.GetMessageHash().ToArray()
                                : null;
                    }
                    if (timestampedHash != null && current.AsSpan().SequenceEqual(timestampedHash))
                    {
                        sealedHashes.Add(Convert.ToHexString(leaf));
                    }
                }
            }
            catch (Exception ex) when (ex is FormatException or AsnContentException or CryptographicException)
            {
                _logger.LogWarning(ex, $"{nameof(FindSealedHashes)}, không đọc được niêm phong");
            }
            return sealedHashes;
        }

        // RFC 4998 xếp hai mã băm theo thứ tự nhị phân tăng dần trước khi ghép
        private static byte[] HashPair(byte[] first, byte[] second)
        {
            return SHA256.HashData(first.AsSpan().SequenceCompareTo(second) <= 0 ? [.. first, .. second] : [.. second, .. first]);
        }

        private static void WriteRoot(AsnWriter writer, byte[] root)
        {
            using (writer.PushSequence())
            {
                writer.WriteObjectIdentifier(PackageSealConst.OID_EVIDENCE);
                using (writer.PushSequence())
                using (writer.PushSequence())
                {
                    using (writer.PushSequence())
                    {
                        writer.WriteObjectIdentifier(PackageSealConst.OID_SHA256);
                    }
                    writer.WriteOctetString(root);
                }
            }
        }
    }
}
