using kho.be.applications.Base.Interfaces.External.Search;
using kho.be.shared.Constants.Search;
using kho.be.shared.Settings;
using Microsoft.Extensions.Options;
using OpenSearch.Client;
using OpenSearch.Net;
using System.Security.Cryptography;

namespace kho.be.infrastructure.external.Search.Implements
{
    // Client giữ kết nối dùng lại nên đăng ký một bản cho cả tiến trình
    public class OpenSearchExternal : ISearchExternal
    {
        private readonly OpenSearchSettings _openSearchSettings;
        private readonly Lazy<OpenSearchClient> _client;

        public OpenSearchExternal(IOptions<OpenSearchSettings> openSearchSettings)
        {
            _openSearchSettings = openSearchSettings.Value;
            _client = new Lazy<OpenSearchClient>(CreateClient);
        }

        public bool IsConfigured => !String.IsNullOrWhiteSpace(_openSearchSettings.Url);

        public void Check()
        {
            var response = _client.Value.Cluster.Health();
            if (!response.IsValid)
            {
                throw new InvalidOperationException($"OpenSearch http={response.ApiCall?.HttpStatusCode}", response.OriginalException);
            }
            // Chỉ có một máy nên trạng thái vàng (chưa có bản sao) là bình thường
            if (response.Status == HealthStatus.Red)
            {
                throw new InvalidOperationException($"OpenSearch status={response.Status}");
            }
        }

        private OpenSearchClient CreateClient()
        {
            var settings = new ConnectionSettings(new Uri(_openSearchSettings.Url))
                .BasicAuthentication(_openSearchSettings.UserName, _openSearchSettings.Password)
                .RequestTimeout(TimeSpan.FromSeconds(OpenSearchConst.REQUEST_TIMEOUT_SECONDS))
                .MaximumRetries(0);
            if (!String.IsNullOrWhiteSpace(_openSearchSettings.CertificateSha256))
            {
                var expectedHash = _openSearchSettings.CertificateSha256.Replace(":", String.Empty).Trim();
                settings = settings.ServerCertificateValidationCallback((_, certificate, _, _) =>
                    certificate != null && certificate.GetCertHashString(HashAlgorithmName.SHA256).Equals(expectedHash, StringComparison.OrdinalIgnoreCase));
            }
            return new OpenSearchClient(settings);
        }
    }
}
