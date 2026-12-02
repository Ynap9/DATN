using Microsoft.Extensions.Logging.Abstractions;
using sh.be.applications.Base.Dtos.DigitalSignature;
using sh.be.infrastructure.external.DigitalSignature.Implements;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Security.Cryptography;

namespace sh.be.tests.DigitalSignature
{
    public class SigningQueueExternalTests
    {
        private const int BatchId = 1;

        private static async Task<(Task<byte[]> Pending, string RequestId, byte[] Data)> StartRequest(SigningQueueExternal queue)
        {
            var data = RandomNumberGenerator.GetBytes(64);
            var pending = queue.RequestSignatureAsync(BatchId, data, CancellationToken.None);
            var request = (await queue.TakeRequestsAsync(BatchId, CancellationToken.None)).Single();
            return (pending, request.RequestId, data);
        }

        [Fact]
        public async Task SubmitSignatures_AcceptsSignatureMadeByTheSessionKey()
        {
            using var pki = new TestPki();
            var queue = new SigningQueueExternal(NullLogger<SigningQueueExternal>.Instance);
            queue.OpenSession(BatchId, pki.Leaf, DateTime.UtcNow.AddHours(1));
            var (pending, requestId, data) = await StartRequest(queue);
            var signature = pki.LeafKey!.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

            queue.SubmitSignatures(BatchId, [new SignatureResultDto { RequestId = requestId, SignatureBase64 = Convert.ToBase64String(signature) }]);

            Assert.Equal(signature, await pending.WaitAsync(TimeSpan.FromSeconds(5)));
        }

        [Theory]
        [InlineData("wrong-key")]
        [InlineData("garbage")]
        public async Task SubmitSignatures_RejectsSignatureThatDoesNotVerifyBeforeTimestamping(string kind)
        {
            using var pki = new TestPki();
            using var otherKey = RSA.Create(2048);
            var queue = new SigningQueueExternal(NullLogger<SigningQueueExternal>.Instance);
            queue.OpenSession(BatchId, pki.Leaf, DateTime.UtcNow.AddHours(1));
            var (pending, requestId, data) = await StartRequest(queue);
            var signature = kind == "wrong-key" ? otherKey.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) : RandomNumberGenerator.GetBytes(256);

            queue.SubmitSignatures(BatchId, [new SignatureResultDto { RequestId = requestId, SignatureBase64 = Convert.ToBase64String(signature) }]);

            var exception = await Assert.ThrowsAsync<UserFriendlyException>(() => pending.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Equal(ErrorCodes.DigitalSignatureErrorSignatureRejected, exception.ErrorCode);
        }

        [Fact]
        public void NextCheckAtUtc_CanBeReadAndRescheduledPerSession()
        {
            using var pki = new TestPki();
            var queue = new SigningQueueExternal(NullLogger<SigningQueueExternal>.Instance);
            var first = DateTime.UtcNow.AddHours(1);
            queue.OpenSession(BatchId, pki.Leaf, first);

            Assert.Equal(first, queue.GetNextCheckAtUtc(BatchId));
            var second = first.AddHours(2);
            queue.SetNextCheckAtUtc(BatchId, second);
            Assert.Equal(second, queue.GetNextCheckAtUtc(BatchId));
        }
    }
}
