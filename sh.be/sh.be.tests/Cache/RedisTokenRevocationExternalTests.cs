using Microsoft.Extensions.Logging.Abstractions;
using sh.be.infrastructure.external.Cache.Base;
using sh.be.infrastructure.external.Cache.Implements;

namespace sh.be.tests.Cache
{
    public class RedisTokenRevocationExternalTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);

        private sealed class FixedTimeProvider : TimeProvider
        {
            private readonly DateTimeOffset _now;

            public FixedTimeProvider(DateTimeOffset now)
            {
                _now = now;
            }

            public override DateTimeOffset GetUtcNow() => _now;
        }

        // Redis chưa cấu hình: mọi thu hồi chỉ sống trong RAM, đúng chế độ dự phòng
        private static RedisTokenRevocationExternal CreateWithoutRedis()
        {
            var connection = new RedisConnection(null, NullLogger<RedisConnection>.Instance);
            return new RedisTokenRevocationExternal(connection, new FixedTimeProvider(Now));
        }

        [Fact]
        public async Task RevokeToken_OnlyThatTokenIsRevoked()
        {
            var revocation = CreateWithoutRedis();

            await revocation.RevokeTokenAsync("jti-1", Now.AddMinutes(30));

            Assert.True(revocation.IsRevoked("jti-1", "user-1", Now.AddMinutes(-10)));
            Assert.False(revocation.IsRevoked("jti-2", "user-1", Now.AddMinutes(-10)));
        }

        [Fact]
        public async Task RevokeToken_AlreadyExpired_IsIgnored()
        {
            var revocation = CreateWithoutRedis();

            await revocation.RevokeTokenAsync("jti-1", Now.AddSeconds(-1));

            Assert.False(revocation.IsRevoked("jti-1", "user-1", Now.AddHours(-1)));
        }

        [Fact]
        public async Task RevokeUserTokens_TokensIssuedUpToCutoffAreRevoked()
        {
            var revocation = CreateWithoutRedis();

            await revocation.RevokeUserTokensAsync("user-1");

            Assert.True(revocation.IsRevoked("jti-old", "user-1", Now.AddMinutes(-59)));
            Assert.True(revocation.IsRevoked("jti-same-second", "user-1", Now.AddMilliseconds(500)));
            Assert.False(revocation.IsRevoked("jti-new", "user-1", Now.AddSeconds(1)));
            Assert.False(revocation.IsRevoked("jti-old", "user-2", Now.AddMinutes(-59)));
        }

        [Fact]
        public void NothingRevoked_MissingIdentifiers_IsNotRevoked()
        {
            var revocation = CreateWithoutRedis();

            Assert.False(revocation.IsRevoked(null, null, Now));
            Assert.False(revocation.IsRevoked("", "", Now));
        }
    }
}
