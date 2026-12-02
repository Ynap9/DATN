using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Ocsp;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.X509;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using X509Certificate = Org.BouncyCastle.X509.X509Certificate;

namespace sh.be.tests.DigitalSignature
{
    public class TestOcspResponder
    {
        public CertificateStatus Status { get; set; } = CertificateStatus.Good;
        public TimeSpan ThisUpdateOffset { get; set; } = TimeSpan.Zero;
        public TimeSpan NextUpdateOffset { get; set; } = TimeSpan.FromHours(3);
        public bool EchoNonce { get; set; } = true;
        public byte[]? FixedNonce { get; set; }
        public RSA? SignerKey { get; set; }
        public X509Certificate2? DelegatedCertificate { get; set; }

        // Phản hồi dựng sẵn cho một chứng thư, không cần request (dùng để nhúng vào DSS của test)
        public byte[] RespondFor(X509Certificate2 subject, X509Certificate2 issuer, RSA issuerKey)
        {
            var request = new OcspReqGenerator();
            request.AddRequest(new CertificateID(CertificateID.HashSha1, new X509CertificateParser().ReadCertificate(issuer.RawData), new X509CertificateParser().ReadCertificate(subject.RawData).SerialNumber));
            var previousEcho = EchoNonce;
            EchoNonce = false;
            try
            {
                return Respond(request.Generate().GetEncoded(), issuer, issuerKey);
            }
            finally
            {
                EchoNonce = previousEcho;
            }
        }

        public byte[] Respond(byte[] requestBytes, X509Certificate2 issuer, RSA issuerKey)
        {
            var parser = new X509CertificateParser();
            var request = new OcspReq(requestBytes);
            var certificateId = request.GetRequestList()[0].GetCertID();
            var issuerCertificate = parser.ReadCertificate(issuer.RawData);
            var signingKey = SignerKey ?? DelegatedCertificate?.GetRSAPrivateKey() ?? issuerKey;
            var privateKey = DotNetUtilities.GetKeyPair(signingKey).Private;

            var generator = new BasicOcspRespGenerator(new RespID(issuerCertificate.SubjectDN));
            var now = DateTime.UtcNow;
            generator.AddResponse(new CertificateID(CertificateID.HashSha1, issuerCertificate, certificateId.SerialNumber), Status, now + ThisUpdateOffset, now + NextUpdateOffset, null);
            if (EchoNonce)
            {
                var nonce = FixedNonce != null ? new DerOctetString(FixedNonce) : Asn1Object.FromByteArray(request.GetExtensionValue(OcspObjectIdentifiers.PkixOcspNonce).GetOctets());
                var extensions = new X509ExtensionsGenerator();
                extensions.AddExtension(OcspObjectIdentifiers.PkixOcspNonce, false, nonce);
                generator.SetResponseExtensions(extensions.Generate());
            }

            X509Certificate[] chain = DelegatedCertificate == null ? [] : [parser.ReadCertificate(DelegatedCertificate.RawData)];
            var basic = generator.Generate(new Asn1SignatureFactory("SHA256WITHRSA", privateKey), chain, now);
            return new OCSPRespGenerator().Generate(OcspRespStatus.Successful, basic).GetEncoded();
        }
    }
}
