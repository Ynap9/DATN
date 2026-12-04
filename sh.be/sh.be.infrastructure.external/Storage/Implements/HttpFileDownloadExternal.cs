using Microsoft.Extensions.Logging;
using sh.be.applications.Base.Dtos.Storage;
using sh.be.applications.Base.Interfaces.External.Storage;
using sh.be.shared.Constants.Http;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Net;
using System.Net.Sockets;

namespace sh.be.infrastructure.external.Storage.Implements
{
    public class HttpFileDownloadExternal : IFileDownloadExternal
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<HttpFileDownloadExternal> _logger;

        public HttpFileDownloadExternal(IHttpClientFactory httpClientFactory, ILogger<HttpFileDownloadExternal> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<FileStreamDto> OpenPdfAsync(string fileUrl, CancellationToken cancellationToken)
        {
            _logger.LogInformation($"{nameof(OpenPdfAsync)}, fileUrl={fileUrl}");
            var fileUri = ToHttpUri(fileUrl);
            var response = await SendAsync(fileUri, cancellationToken);

            var contentType = response.Content.Headers.ContentType?.MediaType;
            if (!response.IsSuccessStatusCode || !HttpConst.ACCEPTED_PDF_CONTENT_TYPES.Contains(contentType, StringComparer.OrdinalIgnoreCase))
            {
                _logger.LogError($"{nameof(OpenPdfAsync)}, fileUrl={fileUrl}, statusCode={response.StatusCode}, contentType={contentType}");
                response.Dispose();
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorFileUnavailable);
            }

            return new FileStreamDto
            {
                Content = await response.Content.ReadAsStreamAsync(cancellationToken),
                ContentType = HttpConst.CONTENT_TYPE_PDF,
                FileName = Path.GetFileName(fileUri.LocalPath),
            };
        }

        // Handler của client tải file: chỉ nối tới IP công khai, trừ host tin cậy. Kiểm ngay lúc mở kết nối nên chặn được cả
        // redirect sang mạng nội bộ lẫn tên miền đổi IP giữa lúc kiểm và lúc tải; tắt proxy vì có proxy thì kết nối mở tới proxy
        public static SocketsHttpHandler CreateHandler(IEnumerable<string> trustedHosts)
        {
            var trusted = new HashSet<string>(trustedHosts, StringComparer.OrdinalIgnoreCase);
            return new SocketsHttpHandler
            {
                UseProxy = false,
                ConnectCallback = async (context, cancellationToken) =>
                {
                    var host = context.DnsEndPoint.Host;
                    var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
                    if (!trusted.Contains(host) && addresses.Any(IsPrivateAddress))
                    {
                        throw new UserFriendlyException(ErrorCodes.ConstructionErrorFileUrlBlocked);
                    }
                    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                    try
                    {
                        await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch
                    {
                        socket.Dispose();
                        throw;
                    }
                },
            };
        }

        // IP không ra internet: loopback, mạng riêng, link-local, CGNAT, multicast / dành riêng, và các dải IPv6 tương ứng
        public static bool IsPrivateAddress(IPAddress address)
        {
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }
            if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
            {
                return true;
            }
            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal || address.IsIPv6Multicast)
                {
                    return true;
                }
                // IPv6 nhúng IPv4 (NAT64 64:ff9b::/96, 6to4 2002::/16, IPv4-compatible ::a.b.c.d) có thể đi tới IPv4 nội bộ: xét IPv4 bên trong
                var v6 = address.GetAddressBytes();
                if (v6[0] == 0x00 && v6[1] == 0x64 && v6[2] == 0xff && v6[3] == 0x9b && v6.Skip(4).Take(8).All(b => b == 0))
                {
                    return IsPrivateAddress(new IPAddress(v6[12..16]));
                }
                if (v6[0] == 0x20 && v6[1] == 0x02)
                {
                    return IsPrivateAddress(new IPAddress(v6[2..6]));
                }
                if (v6.Take(12).All(b => b == 0))
                {
                    return IsPrivateAddress(new IPAddress(v6[12..16]));
                }
                return false;
            }
            var bytes = address.GetAddressBytes();
            return bytes[0] switch
            {
                0 or 10 or 127 => true,
                100 => bytes[1] >= 64 && bytes[1] <= 127,
                169 => bytes[1] == 254,
                172 => bytes[1] >= 16 && bytes[1] <= 31,
                192 => bytes[1] == 168 || (bytes[1] == 0 && bytes[2] == 0),
                198 => bytes[1] == 18 || bytes[1] == 19,
                >= 224 => true,
                _ => false,
            };
        }

        private static Uri ToHttpUri(string fileUrl)
        {
            if (!Uri.TryCreate(fileUrl, UriKind.Absolute, out var fileUri) || (fileUri.Scheme != Uri.UriSchemeHttp && fileUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorFileUnavailable);
            }
            return fileUri;
        }

        private async Task<HttpResponseMessage> SendAsync(Uri fileUri, CancellationToken cancellationToken)
        {
            var httpClient = _httpClientFactory.CreateClient(HttpConst.FILE_DOWNLOAD_HTTP_CLIENT_NAME);
            try
            {
                return await httpClient.GetAsync(fileUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (HttpRequestException ex) when (ex.InnerException is UserFriendlyException blocked)
            {
                _logger.LogWarning($"{nameof(SendAsync)}, fileUri={fileUri}, blocked private address");
                throw blocked;
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                _logger.LogError(ex, $"{nameof(SendAsync)}, fileUri={fileUri}");
                throw new UserFriendlyException(ErrorCodes.ConstructionErrorFileUnavailable);
            }
        }
    }
}
