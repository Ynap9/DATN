using sh.be.infrastructure.external.DigitalSignature.Base;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public static class TestTimestampAuthority
    {
        private const string OID_TST_INFO = "1.2.840.113549.1.9.16.1.4";

        public static byte[] CreateToken(TestPki pki, byte[] signature, DateTimeOffset time)
        {
            // Số serial là INTEGER dương: byte đầu ngẫu nhiên có thể tạo byte thừa hoặc số âm làm bộ mã hoá ASN.1 từ chối
            var serialNumber = RandomNumberGenerator.GetBytes(8);
            serialNumber[0] = (byte)((serialNumber[0] & 0x7F) | 0x01);
            var info = new Rfc3161TimestampTokenInfo(new Oid("1.2.3.4"), new Oid("2.16.840.1.101.3.4.2.1"), SHA256.HashData(signature), serialNumber, time);
            var cms = new SignedCms(new ContentInfo(new Oid(OID_TST_INFO), info.Encode()), false);
            var signer = new CmsSigner(SubjectIdentifierType.IssuerAndSerialNumber, pki.TsaCertificate) { IncludeOption = X509IncludeOption.EndCertOnly };
            signer.SignedAttributes.Add(new AsnEncodedData(new Oid("1.2.840.113549.1.9.16.2.47"), CmsBuilder.BuildSigningCertificateV2(pki.TsaCertificate)));
            cms.ComputeSignature(signer);
            return cms.Encode();
        }
    }
}
