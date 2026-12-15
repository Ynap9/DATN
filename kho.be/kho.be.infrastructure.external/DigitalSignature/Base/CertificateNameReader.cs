using System.Security.Cryptography.X509Certificates;

namespace kho.be.infrastructure.external.DigitalSignature.Base
{
    public static class CertificateNameReader
    {
        private const string OID_ORGANIZATION = "2.5.4.10";
        private const string OID_ORGANIZATIONAL_UNIT = "2.5.4.11";

        // Tên cơ quan của người ký: OU đầu tiên, không có thì O, không có thì null
        public static string? ReadOrganization(X509Certificate2 certificate)
        {
            var values = certificate.SubjectName.EnumerateRelativeDistinguishedNames(false)
                .Select(rdn => (Oid: rdn.GetSingleElementType().Value, Value: rdn.GetSingleElementValue()))
                .ToList();
            return values.FirstOrDefault(v => v.Oid == OID_ORGANIZATIONAL_UNIT).Value ?? values.FirstOrDefault(v => v.Oid == OID_ORGANIZATION).Value;
        }
    }
}
