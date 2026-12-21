using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    public class TimestampExternal : ITimestampExternal
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptions<DigitalSignatureSettings> _settings;
        private readonly ILogger<TimestampExternal> _logger;

        public TimestampExternal(IHttpClientFactory httpClientFactory, IOptions<DigitalSignatureSettings> settings, ILogger<TimestampExternal> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings;
            _logger = logger;
        }

        public Task<byte[]> RequestTokenAsync(byte[] signature, CancellationToken cancellationToken)
        {
            return RequestTokenForHashAsync(SHA256.HashData(signature), cancellationToken);
        }

        // Dấu thời gian tài liệu đóng lên hash SHA-256 của hai đoạn ByteRange, không phải của một chữ ký
        public async Task<byte[]> RequestTokenForHashAsync(byte[] sha256Hash, CancellationToken cancellationToken)
        {
            var delay = TimeSpan.FromSeconds(TimestampConst.RETRY_DELAY_SECONDS);
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await RequestOnceAsync(sha256Hash, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, $"{nameof(RequestTokenForHashAsync)}, attempt={attempt}");
                    if (attempt >= TimestampConst.MAX_ATTEMPTS)
                    {
                        throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorTimestampFailed);
                    }
                }
                await Task.Delay(delay, cancellationToken);
                delay += delay;
            }
        }

        public DateTime? ReadTimeUtc(byte[] token)
        {
            return Rfc3161TimestampToken.TryDecode(token, out var decoded, out _) ? decoded!.TokenInfo.Timestamp.UtcDateTime : null;
        }

        // Xin một token dấu thời gian cho hash của chữ ký tới URL TSA đã cấu hình
        private async Task<byte[]> RequestOnceAsync(byte[] hash, CancellationToken cancellationToken)
        {
            var request = Rfc3161TimestampRequest.CreateFromHash(hash, HashAlgorithmName.SHA256, nonce: RandomNumberGenerator.GetBytes(8), requestSignerCertificates: true);
            using var content = new ByteArrayContent(request.Encode());
            content.Headers.ContentType = new MediaTypeHeaderValue(TimestampConst.CONTENT_TYPE);

            var client = _httpClientFactory.CreateClient(TimestampConst.HTTP_CLIENT_NAME);
            using var response = await client.PostAsync(_settings.Value.Tsa.Url, content, cancellationToken);
            response.EnsureSuccessStatusCode();
            var reply = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            return request.ProcessResponse(reply, out _).AsSignedCms().Encode();
        }
    }
}
