namespace kho.be.shared.Settings
{
    public class AuthServerSettings
    {
        public string Authority { get; set; } = String.Empty;
        public string AppUrl { get; set; } = String.Empty;
        public string SecretKey { get; set; } = String.Empty;
        public string ClientSecret { get; set; } = String.Empty;
    }

    /*public class AuthClientsSettings
    {
        public AuthClientSettings ShThiCong { get; set; } = new();
    }

    public class AuthClientSettings
    {
        public string Secret { get; set; } = String.Empty;
    }*/
}
