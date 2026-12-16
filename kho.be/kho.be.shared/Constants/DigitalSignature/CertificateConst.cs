using kho.be.shared.Settings;

namespace kho.be.shared.Constants.DigitalSignature
{
    public static class CertificateConst
    {
        public const string CERTIFICATE_FOLDER = "Cert";

        public const string ROOT_G1_FILE_NAME = "rootca.crt";
        public const string ROOT_G1_SHA256 = "F7BC89054CEC7F12730D7B8CD3EB7955B163835087E5EB873EDFB584763B3F90";
        public const string SUB_CA_G1_FILE_NAME = "cp.crt";
        public const string SUB_CA_G1_SHA256 = "75E969C07BA35C29C72BBC1BFB880F20F3891A619B00B77EB02CA6160736A1FE";

        public const string ROOT_G2_FILE_NAME = "rootcag2.crt";
        public const string ROOT_G2_SHA256 = "F04BA4B459A7C9A1B971AD9B1CB833E695A80C79AEA63B174B66A70EDFE2FDB8";

        public const string DCSCA_G2_FILE_NAME = "dcscag2.crt";
        public const string DCSCA_G2_SHA256 = "E4B402E3CB4CACC0A20D21FA49BCE76BEB4EB47BA7FFB7A8F71C554DBE561A81";
        public const string CA_G2_FILE_NAME = "cpg2.crt";
        public const string CA_G2_SHA256 = "D8CAB7A4AEF92E6BB2509D7C61CEE7B44F3731B2D21074963530277B366FAE4B";

        public const string ROLE_ROOT = "Root";
        public const string ROLE_INTERMEDIATE = "Intermediate";

        public static readonly IReadOnlyList<CaPinSettings> DEFAULT_CAS =
        [
            new() { File = ROOT_G1_FILE_NAME, Sha256 = ROOT_G1_SHA256, Role = ROLE_ROOT },
            new() { File = SUB_CA_G1_FILE_NAME, Sha256 = SUB_CA_G1_SHA256, Role = ROLE_INTERMEDIATE },
            new() { File = ROOT_G2_FILE_NAME, Sha256 = ROOT_G2_SHA256, Role = ROLE_ROOT },
            new() { File = DCSCA_G2_FILE_NAME, Sha256 = DCSCA_G2_SHA256, Role = ROLE_INTERMEDIATE },
            new() { File = CA_G2_FILE_NAME, Sha256 = CA_G2_SHA256, Role = ROLE_INTERMEDIATE },
        ];
    }
}
