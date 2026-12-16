using kho.be.shared.Constants.DigitalSignature;
using System.Buffers;
using System.Formats.Asn1;
using System.Text;
using System.Text.RegularExpressions;

namespace kho.be.infrastructure.external.DigitalSignature.Base
{
    public static class PdfSignatureReader
    {
        private static readonly Regex SignatureMarker = new(PdfSigningConst.SIGNATURE_MARKER_PATTERN, RegexOptions.Compiled);
        private static readonly Regex ByteRangeValue = new(PdfSigningConst.BYTE_RANGE_PATTERN, RegexOptions.Compiled);

        // Dò dấu hiệu chữ ký theo từng đoạn byte có gối đầu, không dựng chuỗi cho cả file lớn
        public static bool HasSignature(byte[] bytes)
        {
            var chunk = ArrayPool<char>.Shared.Rent(PdfSigningConst.SIGNATURE_SCAN_CHUNK_CHARS + PdfSigningConst.SIGNATURE_SCAN_OVERLAP_CHARS);
            try
            {
                for (var offset = 0; offset < bytes.Length; offset += PdfSigningConst.SIGNATURE_SCAN_CHUNK_CHARS)
                {
                    var length = Math.Min(PdfSigningConst.SIGNATURE_SCAN_CHUNK_CHARS + PdfSigningConst.SIGNATURE_SCAN_OVERLAP_CHARS, bytes.Length - offset);
                    var written = Encoding.Latin1.GetChars(bytes.AsSpan(offset, length), chunk);
                    if (SignatureMarker.IsMatch(chunk.AsSpan(0, written)))
                    {
                        return true;
                    }
                }
                return false;
            }
            finally
            {
                ArrayPool<char>.Shared.Return(chunk);
            }
        }

        // Liệt kê mọi chữ ký theo ByteRange, vùng Contents suy ra từ chính ByteRange nên đọc được cả file nhiều chữ ký và file có DSS nối sau
        public static List<PdfSignature> ReadAll(byte[] bytes)
        {
            var signatures = new List<PdfSignature>();
            var from = 0;
            while (from < bytes.Length)
            {
                var found = bytes.AsSpan(from).IndexOf("/ByteRange"u8);
                if (found < 0)
                {
                    break;
                }
                var at = from + found;
                from = at + 1;

                var byteRange = ByteRangeValue.Match(Encoding.Latin1.GetString(bytes, at, Math.Min(PdfSigningConst.BYTE_RANGE_WINDOW_CHARS, bytes.Length - at)));
                if (!byteRange.Success || byteRange.Index != 0)
                {
                    continue;
                }

                var windowStart = Math.Max(0, at - SignatureValidationConst.SUB_FILTER_WINDOW_BYTES);
                var windowText = Encoding.Latin1.GetString(bytes, windowStart, Math.Min(at + PdfSigningConst.BYTE_RANGE_WINDOW_CHARS + SignatureValidationConst.SUB_FILTER_WINDOW_BYTES, bytes.Length) - windowStart);
                var subFilter = windowText.Length == 0 ? null : Regex.Matches(windowText, @"/SubFilter\s*/([^\s/<>\[\]()]+)").OrderBy(m => Math.Abs(m.Index - (at - windowStart))).FirstOrDefault()?.Groups[1].Value;
                var claimedSignedAt = Regex.Matches(windowText, @"/M\s*\((D:[^)]*)\)").OrderBy(m => Math.Abs(m.Index - (at - windowStart))).FirstOrDefault()?.Groups[1].Value;

                var range = Enumerable.Range(1, 4).Select(i => long.Parse(byteRange.Groups[i].Value)).ToArray();
                var isRangeValid = range[0] == 0 && range[1] >= 0 && range[2] > range[1] && range[3] >= 0 && range[2] + range[3] <= bytes.Length
                    && bytes[range[1]] == '<' && bytes[range[2] - 1] == '>';
                signatures.Add(new PdfSignature
                {
                    Index = signatures.Count,
                    SubFilter = subFilter,
                    ClaimedSignedAt = claimedSignedAt,
                    ByteRange = range,
                    IsRangeValid = isRangeValid,
                    Cms = isRangeValid ? TrimDer(Encoding.Latin1.GetString(bytes, (int)range[1] + 1, (int)(range[2] - range[1] - 2))) : [],
                    SignedEnd = range[2] + range[3],
                    CoversWholeFile = isRangeValid && range[2] + range[3] == bytes.Length,
                });
            }
            return signatures;
        }

        // Ghép hai đoạn được ký của một chữ ký thành mảng để SignedCms kiểm
        public static byte[] ReadSignedContent(byte[] bytes, PdfSignature signature)
        {
            var content = new byte[signature.ByteRange[1] + signature.ByteRange[3]];
            Buffer.BlockCopy(bytes, 0, content, 0, (int)signature.ByteRange[1]);
            Buffer.BlockCopy(bytes, (int)signature.ByteRange[2], content, (int)signature.ByteRange[1], (int)signature.ByteRange[3]);
            return content;
        }

        // Phân loại các object nối sau chữ ký: dữ liệu kiểm tra dài hạn, dấu thời gian tài liệu, chữ ký tiếp theo hay thay đổi không rõ
        public static PdfAppendedContent ClassifyAppended(byte[] bytes, long signedEnd)
        {
            var appended = new PdfAppendedContent();
            if (signedEnd >= bytes.Length)
            {
                return appended;
            }

            var text = Encoding.Latin1.GetString(bytes, (int)signedEnd, bytes.Length - (int)signedEnd);
            var objects = Regex.Matches(text, @"(?<!\d)(\d+)\s+\d+\s+obj\b(.*?)endobj", RegexOptions.Singleline).Select(m => (Number: int.Parse(m.Groups[1].Value), Body: m.Groups[2].Value)).ToList();
            var dataObjects = objects.Where(o => Regex.IsMatch(o.Body, @"/(Certs|OCSPs|CRLs)\s*\[")).SelectMany(o => Regex.Matches(o.Body, @"/(?:Certs|OCSPs|CRLs)\s*\[([^\]]*)\]")
                .SelectMany(m => Regex.Matches(m.Groups[1].Value, @"(\d+)\s+\d+\s+R").Select(r => int.Parse(r.Groups[1].Value)))).ToHashSet();
            var pageUpdates = 0;
            foreach (var (number, body) in objects)
            {
                if (Regex.IsMatch(body, @"/Type\s*/XRef|/Type\s*/Catalog"))
                {
                    appended.HasDss |= body.Contains("/DSS");
                }
                else if (Regex.IsMatch(body, @"/Type\s*/DSS|/(Certs|OCSPs|CRLs)\s*\[") || dataObjects.Contains(number))
                {
                    appended.HasDss = true;
                }
                else if (Regex.IsMatch(body, @"/Type\s*/DocTimeStamp|/SubFilter\s*/ETSI\.RFC3161"))
                {
                    appended.HasDocumentTimestamp = true;
                }
                else if (Regex.IsMatch(body, @"/Type\s*/Sig\b|/FT\s*/Sig\b"))
                {
                    appended.HasLaterSignature = true;
                }
                else if (Regex.IsMatch(body, @"/Type\s*/Page\b"))
                {
                    pageUpdates++;
                }
                else
                {
                    appended.HasUnclassified = true;
                }
            }
            appended.HasUnclassified |= pageUpdates > 0 && !appended.HasLaterSignature;
            return appended;
        }

        // Đọc dữ liệu kiểm tra dài hạn (/DSS) từ catalog: chứng thư, phản hồi OCSP, CRL; không có /DSS thì không dựng chuỗi cả file
        public static PdfDss ReadDss(byte[] bytes)
        {
            var dss = new PdfDss();
            if (bytes.AsSpan().IndexOf("/DSS"u8) < 0)
            {
                return dss;
            }

            var revision = PdfRevisionReader.Load(bytes);
            var catalog = PdfRevisionReader.GetObjectBody(revision, revision.RootObjectNumber) ?? string.Empty;
            var reference = Regex.Match(catalog, @"/DSS\s+(\d+)\s+\d+\s+R");
            string? dictionary = null;
            if (reference.Success)
            {
                dictionary = PdfRevisionReader.GetObjectBody(revision, int.Parse(reference.Groups[1].Value));
            }
            else
            {
                var at = catalog.IndexOf("/DSS", StringComparison.Ordinal);
                var open = at < 0 ? -1 : PdfRevisionReader.SkipWhiteSpace(catalog, at + "/DSS".Length);
                dictionary = open >= 0 && PdfRevisionReader.IsDictionaryStart(catalog, open) ? PdfRevisionReader.ExtractDictionary(catalog, open) : null;
            }
            if (dictionary == null)
            {
                return dss;
            }

            List<byte[]> ReadStreams(string key)
            {
                var array = Regex.Match(dictionary, $@"/{key}\s*\[([^\]]*)\]");
                return array.Success
                    ? Regex.Matches(array.Groups[1].Value, @"(\d+)\s+\d+\s+R").Select(m => PdfRevisionReader.GetRawStreamBytes(revision, int.Parse(m.Groups[1].Value))).OfType<byte[]>().ToList()
                    : [];
            }
            dss.Certificates = ReadStreams("Certs");
            dss.Ocsps = ReadStreams("OCSPs");
            dss.Crls = ReadStreams("CRLs");
            return dss;
        }

        private static byte[] TrimDer(string hex)
        {
            var raw = Convert.FromHexString(hex.Length % 2 == 0 ? hex : hex[..^1]);
            try
            {
                AsnDecoder.ReadEncodedValue(raw, AsnEncodingRules.DER, out _, out _, out var length);
                return raw[..length];
            }
            catch (AsnContentException)
            {
                return raw;
            }
        }
    }

    public class PdfSignature
    {
        public int Index { get; set; }
        public string? SubFilter { get; set; }
        public string? ClaimedSignedAt { get; set; }
        public long[] ByteRange { get; set; } = [];
        public bool IsRangeValid { get; set; }
        public byte[] Cms { get; set; } = [];
        public long SignedEnd { get; set; }
        public bool CoversWholeFile { get; set; }
    }

    public class PdfAppendedContent
    {
        public bool HasDss { get; set; }
        public bool HasDocumentTimestamp { get; set; }
        public bool HasLaterSignature { get; set; }
        public bool HasUnclassified { get; set; }
    }

    public class PdfDss
    {
        public List<byte[]> Certificates { get; set; } = new();
        public List<byte[]> Ocsps { get; set; } = new();
        public List<byte[]> Crls { get; set; } = new();
    }
}
