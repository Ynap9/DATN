using sh.be.infrastructure.external.DigitalSignature.Base;
using sh.be.shared.Constants.DigitalSignature;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public class CmsBuilderTests
    {
        private static X509Certificate2 CreateSelfSignedCertificate(RSA rsa)
        {
            var request = new CertificateRequest("CN=Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        }

        [Fact]
        public void BuildSignedAttributes_ProducesDerSetOfSortedAttributes()
        {
            using var rsa = RSA.Create(2048);
            using var certificate = CreateSelfSignedCertificate(rsa);

            var attributes = CmsBuilder.BuildSignedAttributes(SHA256.HashData([1, 2, 3]), CmsBuilder.BuildSigningCertificateV2(certificate));

            Assert.Equal(PdfSigningConst.CMS_TAG_SET_OF, attributes[0]);
            var reader = new AsnReader(attributes, AsnEncodingRules.DER).ReadSetOf();
            var encodings = new List<byte[]>();
            var oids = new List<string>();
            while (reader.HasData)
            {
                var encoded = reader.PeekEncodedValue().ToArray();
                encodings.Add(encoded);
                oids.Add(new AsnReader(encoded, AsnEncodingRules.DER).ReadSequence().ReadObjectIdentifier());
                reader.ReadEncodedValue();
            }

            Assert.Contains(PdfSigningConst.OID_CONTENT_TYPE, oids);
            Assert.Contains(PdfSigningConst.OID_MESSAGE_DIGEST, oids);
            Assert.Contains(PdfSigningConst.OID_SIGNING_CERTIFICATE_V2, oids);
            Assert.DoesNotContain(PdfSigningConst.OID_SIGNING_TIME, oids);
            for (var i = 1; i < encodings.Count; i++)
            {
                Assert.True(encodings[i - 1].AsSpan().SequenceCompareTo(encodings[i]) <= 0);
            }
        }

        [Fact]
        public void Assemble_ProducesCmsThatVerifiesAgainstDetachedContent()
        {
            using var rsa = RSA.Create(2048);
            using var certificate = CreateSelfSignedCertificate(rsa);
            var content = RandomNumberGenerator.GetBytes(4096);
            var attributes = CmsBuilder.BuildSignedAttributes(SHA256.HashData(content), CmsBuilder.BuildSigningCertificateV2(certificate));
            var signature = rsa.SignData(attributes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            byte[] timestampToken = [0x05, 0x00];

            var cms = CmsBuilder.Assemble(attributes, signature, certificate, [certificate], timestampToken);

            var signedCms = new SignedCms(new ContentInfo(content), true);
            signedCms.Decode(cms);
            signedCms.CheckSignature(true);
            Assert.Single(signedCms.SignerInfos);
            Assert.Single(signedCms.SignerInfos[0].UnsignedAttributes);
        }

        [Fact]
        public void Assemble_RejectsSignedAttributesThatAreNotSetOf()
        {
            using var rsa = RSA.Create(2048);
            using var certificate = CreateSelfSignedCertificate(rsa);

            Assert.ThrowsAny<Exception>(() => CmsBuilder.Assemble([0x30, 0x00], [1], certificate, [certificate], [0x05, 0x00]));
        }
    }
}
