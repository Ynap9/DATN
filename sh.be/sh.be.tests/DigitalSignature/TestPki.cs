using sh.be.shared.Constants.DigitalSignature;
using sh.be.shared.Settings;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace sh.be.tests.DigitalSignature
{
    public sealed class TestPki : IDisposable
    {
        public const string OcspUrl = "http://ocsp.test/";
        public const string AllowedPolicy = "2.16.704.1.1.1.1.1";

        private readonly List<string> _files = [];

        public TestPki(string policy = AllowedPolicy, X509KeyUsageFlags leafKeyUsage = X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation, bool leafEcdsa = false, int leafKeyBits = RevocationConst.MIN_RSA_KEY_BITS)
        {
            var notBefore = DateTimeOffset.UtcNow.AddDays(-1);
            var notAfter = DateTimeOffset.UtcNow.AddDays(30);

            RootKey = RSA.Create(2048);
            var rootRequest = new CertificateRequest("CN=Test Root", RootKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            rootRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            Root = rootRequest.CreateSelfSigned(notBefore, notAfter);

            IntermediateKey = RSA.Create(2048);
            var intermediateRequest = new CertificateRequest("CN=Test CA", IntermediateKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            intermediateRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            intermediateRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            intermediateRequest.CertificateExtensions.Add(new X509AuthorityInformationAccessExtension([OcspUrl], null));
            Intermediate = intermediateRequest.Create(Root, notBefore, notAfter, RandomNumberGenerator.GetBytes(8)).CopyWithPrivateKey(IntermediateKey);

            var leafRequest = leafEcdsa
                ? new CertificateRequest("CN=Test Signer", ECDsa.Create(ECCurve.NamedCurves.nistP256), HashAlgorithmName.SHA256)
                : new CertificateRequest("CN=Test Signer", LeafKey = RSA.Create(leafKeyBits), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            leafRequest.CertificateExtensions.Add(new X509KeyUsageExtension(leafKeyUsage, true));
            leafRequest.CertificateExtensions.Add(new X509AuthorityInformationAccessExtension([OcspUrl], null));
            var policyWriter = new AsnWriter(AsnEncodingRules.DER);
            policyWriter.PushSequence();
            policyWriter.PushSequence();
            policyWriter.WriteObjectIdentifier(policy);
            policyWriter.PopSequence();
            policyWriter.PopSequence();
            leafRequest.CertificateExtensions.Add(new X509Extension(new Oid(RevocationConst.OID_CERTIFICATE_POLICIES), policyWriter.Encode(), false));
            Leaf = leafRequest.Create(Intermediate.SubjectName, X509SignatureGenerator.CreateForRSA(IntermediateKey, RSASignaturePadding.Pkcs1), notBefore, notAfter, RandomNumberGenerator.GetBytes(8));

            TsaKey = RSA.Create(2048);
            var tsaRequest = new CertificateRequest("CN=Test TSA", TsaKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            tsaRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
            tsaRequest.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.8")], true));
            TsaCertificate = tsaRequest.Create(Root.SubjectName, X509SignatureGenerator.CreateForRSA(RootKey, RSASignaturePadding.Pkcs1), notBefore, notAfter, RandomNumberGenerator.GetBytes(8))
                .CopyWithPrivateKey(TsaKey);

            Settings = new DigitalSignatureSettings();
            Settings.Trust.Cas.Add(WritePin(Root, CertificateConst.ROLE_ROOT));
            Settings.Trust.Cas.Add(WritePin(Intermediate, CertificateConst.ROLE_INTERMEDIATE));
        }

        public RSA RootKey { get; }
        public RSA IntermediateKey { get; }
        public RSA? LeafKey { get; }
        public RSA TsaKey { get; }
        public X509Certificate2 TsaCertificate { get; }
        public X509Certificate2 Root { get; }
        public X509Certificate2 Intermediate { get; }
        public X509Certificate2 Leaf { get; }
        public DigitalSignatureSettings Settings { get; }

        private CaPinSettings WritePin(X509Certificate2 certificate, string role)
        {
            var directory = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, CertificateConst.CERTIFICATE_FOLDER)).FullName;
            var fileName = $"testpki-{Guid.NewGuid():N}.crt";
            File.WriteAllBytes(Path.Combine(directory, fileName), certificate.RawData);
            _files.Add(Path.Combine(directory, fileName));
            return new CaPinSettings { File = fileName, Sha256 = certificate.GetCertHashString(HashAlgorithmName.SHA256), Role = role };
        }

        public void Dispose()
        {
            _files.ForEach(File.Delete);
            Root.Dispose();
            Intermediate.Dispose();
            Leaf.Dispose();
            TsaCertificate.Dispose();
            TsaKey.Dispose();
            RootKey.Dispose();
            IntermediateKey.Dispose();
            LeafKey?.Dispose();
        }
    }
}
