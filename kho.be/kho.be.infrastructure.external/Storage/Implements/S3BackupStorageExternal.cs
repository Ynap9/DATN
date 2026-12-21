using Amazon.S3;
using Amazon.S3.Model;
using kho.be.applications.Base.Interfaces.External.Storage;
using kho.be.infrastructure.external.Storage.Base;
using kho.be.shared.Constants.Storage;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using kho.be.shared.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace kho.be.infrastructure.external.Storage.Implements
{
    public class S3BackupStorageExternal : IBackupStorageExternal
    {
        private readonly BackupSecondarySettings _settings;
        private readonly IFileStorageExternal _fileStorageExternal;
        private readonly ILogger<S3BackupStorageExternal> _logger;
        private readonly Lazy<AmazonS3Client> _client;

        public S3BackupStorageExternal(IOptions<BackupSettings> backupSettings, IFileStorageExternal fileStorageExternal, ILogger<S3BackupStorageExternal> logger)
        {
            _settings = backupSettings.Value.Secondary;
            _fileStorageExternal = fileStorageExternal;
            _logger = logger;
            _client = new Lazy<AmazonS3Client>(CreateClient);
        }

        public bool IsConfigured => !String.IsNullOrWhiteSpace(_settings.Endpoint) && !String.IsNullOrWhiteSpace(_settings.Bucket);

        // Liệt kê tối đa một object thay vì HEAD bucket (MinIO sau Cloudflare có thể trả 403 cho HEAD đầu tiên)
        public async Task CheckBucketAsync(CancellationToken cancellationToken = default)
        {
            await _client.Value.ListObjectsV2Async(new ListObjectsV2Request { BucketName = _settings.Bucket, MaxKeys = 1 }, cancellationToken);
        }

        public async IAsyncEnumerable<StorageObjectInfo> ListAsync(string prefix, DateTime? modifiedAfterUtc = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var item in S3ListHelper.ListAsync(_client.Value, _settings.Bucket, prefix, modifiedAfterUtc, cancellationToken))
            {
                yield return item;
            }
        }

        // Tải từ bucket chính ra tệp tạm (tính SHA-256 trong lúc ghi) rồi đưa lên bucket thứ hai
        public async Task<BackupCopyResult> CopyFromPrimaryAsync(string primaryKey, string backupKey, CancellationToken cancellationToken = default)
        {
            await using var temp = CreateTempFile();
            var sha256 = await WriteHashedAsync(temp, destination => _fileStorageExternal.DownloadToAsync(primaryKey, destination, cancellationToken));
            temp.Position = 0;
            await PutAsync(temp, backupKey, StorageConst.ContentTypeOf(primaryKey), cancellationToken);
            return new BackupCopyResult(temp.Length, sha256, true);
        }

        public async Task<BackupCopyResult> CopyToPrimaryAsync(string backupKey, string primaryKey, string? expectedSha256 = null, CancellationToken cancellationToken = default)
        {
            await using var temp = CreateTempFile();
            var sha256 = await WriteHashedAsync(temp, async destination =>
            {
                using var response = await _client.Value.GetObjectAsync(_settings.Bucket, backupKey, cancellationToken);
                await response.ResponseStream.CopyToAsync(destination, cancellationToken);
            });
            if (expectedSha256 != null && !String.Equals(expectedSha256, sha256, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning($"{nameof(CopyToPrimaryAsync)}, backupKey={backupKey}: SHA-256 lệch, không ghi về bucket chính");
                return new BackupCopyResult(temp.Length, sha256, false);
            }
            // Hàm tải lên của bucket chính đóng luồng sau khi gửi nên lấy dung lượng trước
            var size = temp.Length;
            temp.Position = 0;
            await _fileStorageExternal.UploadPrivateAsync(temp, primaryKey, StorageConst.ContentTypeOf(primaryKey), cancellationToken);
            return new BackupCopyResult(size, sha256, true);
        }

        public Task UploadAsync(Stream content, string backupKey, string contentType, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation($"{nameof(UploadAsync)}, backupKey={backupKey}");
            return PutAsync(content, backupKey, contentType, cancellationToken);
        }

        public async Task<byte[]> DownloadAsync(string backupKey, CancellationToken cancellationToken = default)
        {
            using var response = await _client.Value.GetObjectAsync(_settings.Bucket, backupKey, cancellationToken);
            using var buffer = new MemoryStream();
            await response.ResponseStream.CopyToAsync(buffer, cancellationToken);
            return buffer.ToArray();
        }

        public string GetTemporaryUrl(string backupKey, string fileName, TimeSpan lifetime)
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _settings.Bucket,
                Key = backupKey,
                Expires = DateTime.UtcNow.Add(lifetime),
                Protocol = _settings.UseSsl ? Protocol.HTTPS : Protocol.HTTP,
            };
            request.ResponseHeaderOverrides.ContentDisposition = $"{StorageConst.DISPOSITION_ATTACHMENT}; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";
            return _client.Value.GetPreSignedURL(request);
        }

        public async Task DeleteAsync(string backupKey, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation($"{nameof(DeleteAsync)}, backupKey={backupKey}");
            await _client.Value.DeleteObjectAsync(_settings.Bucket, backupKey, cancellationToken);
        }

        public async Task DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation($"{nameof(DeleteByPrefixAsync)}, prefix={prefix}");
            if (String.IsNullOrWhiteSpace(prefix))
            {
                throw new ArgumentException(nameof(prefix));
            }
            var keys = new List<string>();
            await foreach (var item in ListAsync(prefix, null, cancellationToken))
            {
                keys.Add(item.Key);
            }
            // Xoá từng object: MinIO đòi Content-MD5 cho DeleteObjects mà SDK mới không gửi
            foreach (var key in keys)
            {
                await _client.Value.DeleteObjectAsync(_settings.Bucket, key, cancellationToken);
            }
        }

        private async Task PutAsync(Stream content, string backupKey, string contentType, CancellationToken cancellationToken)
        {
            if (content.CanSeek && content.Length - content.Position > StorageConst.MULTIPART_THRESHOLD_BYTES)
            {
                await PutMultipartAsync(content, backupKey, contentType, cancellationToken);
                return;
            }
            var start = content.CanSeek ? content.Position : 0;
            await RetryAsync(backupKey, content.CanSeek, async () =>
            {
                if (content.CanSeek)
                {
                    content.Position = start;
                }
                await _client.Value.PutObjectAsync(new PutObjectRequest
                {
                    BucketName = _settings.Bucket,
                    Key = backupKey,
                    InputStream = content,
                    ContentType = contentType,
                    AutoCloseStream = false,
                    UseChunkEncoding = false,
                }, cancellationToken);
            }, cancellationToken);
        }

        // Gửi lại khi máy chủ trả lỗi 5xx; luồng không tua lại được thì chỉ gửi một lần
        private async Task RetryAsync(string backupKey, bool canRetry, Func<Task> send, CancellationToken cancellationToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await send();
                    return;
                }
                catch (AmazonS3Exception ex) when (canRetry && attempt < StorageConst.PUT_ATTEMPTS && (int)ex.StatusCode >= 500)
                {
                    _logger.LogWarning($"{nameof(RetryAsync)}, backupKey={backupKey}, attempt={attempt}, status={(int)ex.StatusCode}: gửi lại");
                    await Task.Delay(StorageConst.PUT_RETRY_DELAY_MILLISECONDS, cancellationToken);
                }
            }
        }

        // Tải từng phần (bản CSDL lớn); lỗi giữa chừng thì huỷ phiên để không để lại phần rác trên bucket
        private async Task PutMultipartAsync(Stream content, string backupKey, string contentType, CancellationToken cancellationToken)
        {
            var uploadId = (await _client.Value.InitiateMultipartUploadAsync(new InitiateMultipartUploadRequest
            {
                BucketName = _settings.Bucket,
                Key = backupKey,
                ContentType = contentType,
            }, cancellationToken)).UploadId;
            try
            {
                var parts = new List<PartETag>();
                var buffer = new byte[StorageConst.MULTIPART_PART_BYTES];
                var partNumber = 1;
                while (true)
                {
                    var read = 0;
                    int count;
                    while (read < buffer.Length && (count = await content.ReadAsync(buffer.AsMemory(read, buffer.Length - read), cancellationToken)) > 0)
                    {
                        read += count;
                    }
                    if (read == 0)
                    {
                        break;
                    }
                    string? etag = null;
                    await RetryAsync(backupKey, true, async () =>
                    {
                        using var part = new MemoryStream(buffer, 0, read, false);
                        etag = (await _client.Value.UploadPartAsync(new UploadPartRequest
                        {
                            BucketName = _settings.Bucket,
                            Key = backupKey,
                            UploadId = uploadId,
                            PartNumber = partNumber,
                            InputStream = part,
                            PartSize = read,
                            UseChunkEncoding = false,
                        }, cancellationToken)).ETag;
                    }, cancellationToken);
                    parts.Add(new PartETag(partNumber, etag));
                    partNumber++;
                }
                await _client.Value.CompleteMultipartUploadAsync(new CompleteMultipartUploadRequest
                {
                    BucketName = _settings.Bucket,
                    Key = backupKey,
                    UploadId = uploadId,
                    PartETags = parts,
                }, cancellationToken);
            }
            catch
            {
                try
                {
                    await _client.Value.AbortMultipartUploadAsync(_settings.Bucket, backupKey, uploadId, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"{nameof(PutMultipartAsync)} abort backupKey={backupKey}");
                }
                throw;
            }
        }

        private static FileStream CreateTempFile() => new(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None,
            StorageConst.COPY_BUFFER_BYTES, FileOptions.DeleteOnClose | FileOptions.Asynchronous);

        private static async Task<string> WriteHashedAsync(FileStream temp, Func<Stream, Task> write)
        {
            using var sha = SHA256.Create();
            await using (var hashing = new CryptoStream(temp, sha, CryptoStreamMode.Write, leaveOpen: true))
            {
                await write(hashing);
            }
            return Convert.ToHexString(sha.Hash!).ToLowerInvariant();
        }

        private AmazonS3Client CreateClient()
        {
            if (!IsConfigured)
            {
                throw new UserFriendlyException(ErrorCodes.BackupErrorSecondaryNotConfigured);
            }
            var serviceUrl = _settings.Endpoint.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? _settings.Endpoint
                : (_settings.UseSsl ? "https://" : "http://") + _settings.Endpoint;
            return new AmazonS3Client(_settings.AccessKey, _settings.SecretKey, new AmazonS3Config
            {
                ServiceURL = serviceUrl,
                ForcePathStyle = true,
                AuthenticationRegion = _settings.Region,
            });
        }
    }
}
