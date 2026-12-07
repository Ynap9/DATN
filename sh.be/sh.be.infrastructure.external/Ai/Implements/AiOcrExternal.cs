using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using sh.be.applications.Base.Dtos.Ai;
using sh.be.applications.Base.Interfaces.External.Ai;
using sh.be.shared.Constants.Ai;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using sh.be.shared.Settings;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace sh.be.infrastructure.external.Ai.Implements
{
    public class AiOcrExternal : IAiOcrExternal
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptions<AiOcrSettings> _settings;
        private readonly ILogger<AiOcrExternal> _logger;

        public AiOcrExternal(IHttpClientFactory httpClientFactory, IOptions<AiOcrSettings> settings, ILogger<AiOcrExternal> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings;
            _logger = logger;
        }

        // Gửi một văn bản sang sh.ai; lỗi nghiệp vụ của OCR nằm trong kết quả, chỉ lỗi không tới được sh.ai mới ném
        public async Task<AiOcrExtractResultDto> ExtractAsync(AiOcrExtractRequestDto request, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(ExtractAsync)}, correlationId={request.CorrelationId}");
            try
            {
                var client = _httpClientFactory.CreateClient(AiOcrConst.HTTP_CLIENT_NAME);
                using var message = new HttpRequestMessage(HttpMethod.Post, AiOcrConst.EXTRACT_PATH)
                {
                    Content = JsonContent.Create(request, options: JsonOptions)
                };
                message.Headers.Add(AiOcrConst.INTERNAL_KEY_HEADER, _settings.Value.InternalKey);
                using var response = await client.SendAsync(message, cancellationToken);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<AiOcrExtractResultDto>(JsonOptions, cancellationToken)
                    ?? throw new InvalidDataException("sh.ai trả nội dung rỗng");
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, $"{nameof(ExtractAsync)}, correlationId={request.CorrelationId}");
                throw new UserFriendlyException(ErrorCodes.AiErrorOcrServiceUnavailable, ex);
            }
        }

        // Hỏi route sống của sh.ai (không cần khoá); lỗi mạng hoặc khác 2xx thì ném
        public async Task CheckHealthAsync(CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(AiOcrConst.HTTP_CLIENT_NAME);
            using var response = await client.GetAsync(AiOcrConst.HEALTH_PATH, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
    }
}
