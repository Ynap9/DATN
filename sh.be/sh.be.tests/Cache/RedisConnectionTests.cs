using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using sh.be.infrastructure.external.Cache.Base;

namespace sh.be.tests.Cache
{
    public class RedisConnectionTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void EmptyConnectionString_IsNotConfiguredAndDoesNotConnect(string? connectionString)
        {
            using var connection = new RedisConnection(connectionString, NullLogger<RedisConnection>.Instance);

            Assert.False(connection.IsConfigured);
            Assert.False(connection.IsConnected);
            Assert.Null(connection.TryGetDatabase());
        }

        [Fact]
        public void UnreachableServer_DoesNotThrowAndReturnsNoDatabase()
        {
            using var connection = new RedisConnection("127.0.0.1:1", NullLogger<RedisConnection>.Instance);

            Assert.True(connection.IsConfigured);
            Assert.False(connection.IsConnected);
            Assert.Null(connection.TryGetDatabase());
        }

        [Fact]
        public void InvalidConnectionString_DoesNotThrow()
        {
            using var connection = new RedisConnection("127.0.0.1:1,connectTimeout=abc", NullLogger<RedisConnection>.Instance);

            Assert.True(connection.IsConfigured);
            Assert.Null(connection.TryGetDatabase());
        }

        [Fact]
        public async Task HealthCheck_UnreachableServer_IsDegraded()
        {
            using var connection = new RedisConnection("127.0.0.1:1", NullLogger<RedisConnection>.Instance);
            var healthCheck = new RedisHealthCheck(connection);

            var result = await healthCheck.CheckHealthAsync(new HealthCheckContext());

            Assert.Equal(HealthStatus.Degraded, result.Status);
        }
    }
}
