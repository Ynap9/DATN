using Microsoft.Extensions.Logging;
using kho.be.applications.Base.Dtos.DigitalSignature;
using kho.be.applications.Base.Interfaces.External.DigitalSignature;
using kho.be.shared.Constants.DigitalSignature;
using kho.be.shared.HttpRequest.Error;
using kho.be.shared.HttpRequest.Exception;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace kho.be.infrastructure.external.DigitalSignature.Implements
{
    public class SigningQueueExternal : ISigningQueueExternal
    {
        private readonly ILogger<SigningQueueExternal> _logger;
        private readonly ConcurrentDictionary<int, SigningSession> _sessions = new();

        public SigningQueueExternal(ILogger<SigningQueueExternal> logger)
        {
            _logger = logger;
        }

        // Mở phiên ký của lô với chứng thư và hạn kiểm lại trạng thái thu hồi, thay phiên cũ nếu có
        public void OpenSession(int signingBatchId, X509Certificate2 certificate, DateTime nextCheckAtUtc)
        {
            _logger.LogInformation($"{nameof(OpenSession)}, signingBatchId={signingBatchId}, thumbprint={certificate.Thumbprint}");
            CloseSession(signingBatchId);
            _sessions[signingBatchId] = new SigningSession(certificate, nextCheckAtUtc);
        }

        public void CloseSession(int signingBatchId)
        {
            if (_sessions.TryRemove(signingBatchId, out var session))
            {
                _logger.LogInformation($"{nameof(CloseSession)}, signingBatchId={signingBatchId}");
                session.Close();
            }
        }

        public bool IsSessionAlive(int signingBatchId)
        {
            return _sessions.ContainsKey(signingBatchId);
        }

        public string? GetSessionThumbprint(int signingBatchId)
        {
            return _sessions.TryGetValue(signingBatchId, out var session) ? session.Certificate.Thumbprint : null;
        }

        // Thời điểm phải kiểm lại trạng thái thu hồi của chứng thư phiên
        public DateTime GetNextCheckAtUtc(int signingBatchId)
        {
            return GetSession(signingBatchId).NextCheckAtUtc;
        }

        // Đặt hạn kiểm lại mới sau khi kiểm thành công
        public void SetNextCheckAtUtc(int signingBatchId, DateTime nextCheckAtUtc)
        {
            GetSession(signingBatchId).NextCheckAtUtc = nextCheckAtUtc;
        }

        public X509Certificate2 CopySessionCertificate(int signingBatchId)
        {
            return X509CertificateLoader.LoadCertificate(GetSession(signingBatchId).Certificate.RawData);
        }

        // Xếp một yêu cầu ký cho plugin và chờ chữ ký trả về, giữ lại dữ liệu để kiểm chữ ký khi nhận
        public async Task<byte[]> RequestSignatureAsync(int signingBatchId, byte[] data, CancellationToken cancellationToken)
        {
            var session = GetSession(signingBatchId);
            var request = new SignatureRequestDto { RequestId = Guid.NewGuid().ToString("N"), DataBase64 = Convert.ToBase64String(data) };
            var completion = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
            session.Waiting[request.RequestId] = new PendingRequest(completion, data);
            session.Requests.Enqueue(request);
            session.Available.Release();
            try
            {
                return await completion.Task.WaitAsync(TimeSpan.FromSeconds(SigningBatchConst.SIGNATURE_TIMEOUT_SECONDS), cancellationToken);
            }
            catch (TimeoutException)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningRequestTimeout);
            }
            finally
            {
                session.Waiting.TryRemove(request.RequestId, out _);
            }
        }

        public async Task<List<SignatureRequestDto>> TakeRequestsAsync(int signingBatchId, CancellationToken cancellationToken)
        {
            var session = GetSession(signingBatchId);
            var requests = new List<SignatureRequestDto>();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, session.Closed.Token);
            try
            {
                if (!await session.Available.WaitAsync(TimeSpan.FromSeconds(SigningBatchConst.LONG_POLL_SECONDS), cancellation.Token))
                {
                    return requests;
                }
            }
            catch (OperationCanceledException) when (session.Closed.IsCancellationRequested)
            {
                throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen);
            }

            do
            {
                if (session.Requests.TryDequeue(out var request) && session.Waiting.ContainsKey(request.RequestId))
                {
                    requests.Add(request);
                }
            }
            while (requests.Count < SigningBatchConst.REQUEST_BATCH_SIZE && session.Available.Wait(0));
            return requests;
        }

        // Nhận chữ ký từ plugin, kiểm ngay bằng khoá công khai của chứng thư phiên trước khi giao cho chặng hoàn tất
        public void SubmitSignatures(int signingBatchId, List<SignatureResultDto> results)
        {
            var session = GetSession(signingBatchId);
            using var publicKey = session.Certificate.GetRSAPublicKey();
            foreach (var result in results.Where(r => !r.IsSessionLost))
            {
                if (!session.Waiting.TryRemove(result.RequestId, out var pending))
                {
                    continue;
                }

                var signature = DecodeSignature(result.SignatureBase64);
                if (signature == null || publicKey == null || !publicKey.VerifyData(pending.Data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                {
                    _logger.LogWarning($"{nameof(SubmitSignatures)}, signingBatchId={signingBatchId}, requestId={result.RequestId}, error={result.Error}");
                    pending.Completion.TrySetException(new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSignatureRejected));
                    continue;
                }
                pending.Completion.TrySetResult(signature);
            }

            if (results.Any(r => r.IsSessionLost))
            {
                CloseSession(signingBatchId);
            }
        }

        private SigningSession GetSession(int signingBatchId)
        {
            return _sessions.TryGetValue(signingBatchId, out var session)
                ? session
                : throw new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen);
        }

        private static byte[]? DecodeSignature(string? signatureBase64)
        {
            var buffer = new byte[(signatureBase64?.Length ?? 0) * 3 / 4];
            return !string.IsNullOrWhiteSpace(signatureBase64) && Convert.TryFromBase64String(signatureBase64, buffer, out var length) && length > 0
                ? buffer[..length]
                : null;
        }

        private sealed record PendingRequest(TaskCompletionSource<byte[]> Completion, byte[] Data);

        private sealed class SigningSession(X509Certificate2 certificate, DateTime nextCheckAtUtc)
        {
            public X509Certificate2 Certificate { get; } = certificate;
            public DateTime NextCheckAtUtc { get; set; } = nextCheckAtUtc;
            public ConcurrentQueue<SignatureRequestDto> Requests { get; } = new();
            public ConcurrentDictionary<string, PendingRequest> Waiting { get; } = new();
            public SemaphoreSlim Available { get; } = new(0);
            public CancellationTokenSource Closed { get; } = new();

            public void Close()
            {
                Closed.Cancel();
                foreach (var pending in Waiting.Values)
                {
                    pending.Completion.TrySetException(new UserFriendlyException(ErrorCodes.DigitalSignatureErrorSigningSessionNotOpen));
                }
                Certificate.Dispose();
            }
        }
    }
}
