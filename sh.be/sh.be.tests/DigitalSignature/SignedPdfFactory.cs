using Microsoft.Extensions.Logging.Abstractions;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Base;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace sh.be.tests.DigitalSignature
{
    public static class SignedPdfFactory
    {
        private static readonly PdfSignerExternal Signer = new(NullLogger<PdfSignerExternal>.Instance);

        private static PdfPreparedSignatureDto Prepare(TestPki pki, byte[] pdf, out PdfSigningContextDto context, DssEvidenceDto? evidence = null)
        {
            context = Signer.CreateContext(pki.Leaf, [pki.Leaf, pki.Intermediate], new PdfSigningOptionsDto { DigitalSignatureColor = "#000000", DigitalSignatureFont = "Arial", DigitalSignatureFontSize = 10 });
            return Signer.Prepare(pdf, context, DateTime.Now, evidence);
        }

        // Ký bằng đúng đường của hệ thống: signedAttributes do CmsBuilder dựng, khoá của người ký, token TSA giả đóng lên chữ ký
        public static byte[] SignWithTimestamp(TestPki pki, byte[] pdf, DateTimeOffset? signedAt = null, DssEvidenceDto? evidence = null)
        {
            var prepared = Prepare(pki, pdf, out var context, evidence);
            var signature = pki.LeafKey!.SignData(prepared.SignedAttributes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return Signer.Complete(prepared, signature, TestTimestampAuthority.CreateToken(pki, signature, signedAt ?? DateTimeOffset.UtcNow), context);
        }

        // Ký bằng SignedCms của .NET, không dấu thời gian, có signing-time: đại diện công cụ ký khác
        public static byte[] SignWithDotNetAndSigningTime(TestPki pki, byte[] pdf)
        {
            var prepared = Prepare(pki, pdf, out _);
            var signed = prepared.Bytes;
            var range = PdfSignatureReader.ReadAll(signed).Single().ByteRange;
            var content = new byte[range[1] + range[3]];
            Buffer.BlockCopy(signed, 0, content, 0, (int)range[1]);
            Buffer.BlockCopy(signed, (int)range[2], content, (int)range[1], (int)range[3]);
            using var certificate = pki.Leaf.CopyWithPrivateKey(pki.LeafKey!);
            var cms = new SignedCms(new ContentInfo(content), true);
            var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, certificate) { IncludeOption = X509IncludeOption.EndCertOnly };
            signer.SignedAttributes.Add(new Pkcs9SigningTime());
            signer.SignedAttributes.Add(new AsnEncodedData(new Oid("1.2.840.113549.1.9.16.2.47"), CmsBuilder.BuildSigningCertificateV2(certificate)));
            cms.ComputeSignature(signer);
            Encoding.Latin1.GetBytes(Convert.ToHexString(cms.Encode())).CopyTo(signed, prepared.ContentsHexStart);
            return signed;
        }

        // Nối một bản /DSS (xref dạng bảng, đủ cho file mẫu của test) chứa chứng thư và phản hồi OCSP
        public static byte[] AppendDss(byte[] signedPdf, IEnumerable<byte[]> certificates, IEnumerable<byte[]> ocspResponses)
        {
            var revision = PdfRevisionReader.Load(signedPdf);
            var builder = new StringBuilder();
            var offsets = new SortedDictionary<int, long>();
            var next = revision.Size;
            long Position() => signedPdf.Length + builder.Length;
            string Stream(IEnumerable<byte[]> items)
            {
                var references = new List<string>();
                foreach (var item in items)
                {
                    offsets[next] = Position();
                    builder.Append($"{next} 0 obj\n<< /Length {item.Length} >>\nstream\n").Append(Encoding.Latin1.GetString(item)).Append("\nendstream\nendobj\n");
                    references.Add($"{next} 0 R");
                    next++;
                }
                return string.Join(" ", references);
            }

            var certReferences = Stream(certificates);
            var ocspReferences = Stream(ocspResponses);
            var dssNumber = next++;
            offsets[dssNumber] = Position();
            builder.Append($"{dssNumber} 0 obj\n<< /Type /DSS /Certs [{certReferences}] /OCSPs [{ocspReferences}] >>\nendobj\n");
            var catalog = PdfRevisionReader.GetObjectBody(revision, revision.RootObjectNumber)!;
            offsets[revision.RootObjectNumber] = Position();
            builder.Append($"{revision.RootObjectNumber} 0 obj\n{catalog[..catalog.LastIndexOf(">>", StringComparison.Ordinal)]}/DSS {dssNumber} 0 R>>\nendobj\n");

            var xrefOffset = Position();
            builder.Append("xref\n");
            foreach (var (number, offset) in offsets)
            {
                builder.Append($"{number} 1\n{offset:D10} 00000 n\r\n");
            }
            builder.Append($"trailer\n<< /Size {next} /Root {revision.RootObjectNumber} 0 R {(revision.InfoRaw != null ? "/Info " + revision.InfoRaw : "")} /Prev {revision.LastXrefOffset} >>\nstartxref\n{xrefOffset}\n%%EOF\n");
            return [.. signedPdf, .. Encoding.Latin1.GetBytes(builder.ToString())];
        }
    }
}
