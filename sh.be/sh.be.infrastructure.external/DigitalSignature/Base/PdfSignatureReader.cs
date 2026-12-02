using sh.be.shared.Constants.DigitalSignature;
using System.Buffers;
using System.Formats.Asn1;
using System.Text;
using System.Text.RegularExpressions;

namespace sh.be.infrastructure.external.DigitalSignature.Base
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

        // Đọc chữ ký cuối file: tìm ByteRange và Contents cuối bằng so khớp byte, chỉ giải mã đoạn quanh chúng
        public static PdfSignature? ReadLast(byte[] bytes)
        {
            var byteRangeAt = bytes.AsSpan().LastIndexOf("/ByteRange"u8);
            if (byteRangeAt < 0)
            {
                return null;
            }

            var hexStart = -1;
            var searchEnd = bytes.Length;
            while (hexStart < 0)
            {
                var contentsAt = bytes.AsSpan(0, searchEnd).LastIndexOf("/Contents"u8);
                if (contentsAt < 0)
                {
                    return null;
                }
                var next = contentsAt + "/Contents".Length;
                while (next < bytes.Length && char.IsWhiteSpace((char)bytes[next]))
                {
                    next++;
                }
                hexStart = next + 1 < bytes.Length && bytes[next] == '<' && bytes[next + 1] != '<' ? next + 1 : -1;
                searchEnd = contentsAt;
            }

            var hexEnd = Array.IndexOf(bytes, (byte)'>', hexStart);
            var byteRange = ByteRangeValue.Match(Encoding.Latin1.GetString(bytes, byteRangeAt, Math.Min(PdfSigningConst.BYTE_RANGE_WINDOW_CHARS, bytes.Length - byteRangeAt)));
            if (hexEnd <= hexStart || !byteRange.Success)
            {
                return null;
            }

            var hex = Encoding.Latin1.GetString(bytes, hexStart, hexEnd - hexStart);
            if (!hex.All(Uri.IsHexDigit))
            {
                return null;
            }

            var firstOffset = int.Parse(byteRange.Groups[1].Value);
            var firstLength = int.Parse(byteRange.Groups[2].Value);
            var secondOffset = int.Parse(byteRange.Groups[3].Value);
            var secondLength = int.Parse(byteRange.Groups[4].Value);
            if (firstOffset < 0 || firstLength < 0 || secondLength < 0 || secondOffset < firstOffset + firstLength || secondOffset + secondLength > bytes.Length)
            {
                return null;
            }

            var signedContent = new byte[firstLength + secondLength];
            Array.Copy(bytes, firstOffset, signedContent, 0, firstLength);
            Array.Copy(bytes, secondOffset, signedContent, firstLength, secondLength);
            return new PdfSignature
            {
                SignedContent = signedContent,
                Cms = TrimDer(hex),
                CoversWholeFile = firstOffset == 0
                    && firstLength == hexStart - 1
                    && secondOffset == hexStart + hex.Length + 1
                    && secondOffset + secondLength == bytes.Length,
            };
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
        public byte[] SignedContent { get; set; } = [];
        public byte[] Cms { get; set; } = [];
        public bool CoversWholeFile { get; set; }
    }
}
