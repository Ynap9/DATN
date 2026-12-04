using sh.be.infrastructure.external.Storage.Implements;
using sh.be.shared.HttpRequest.Error;
using sh.be.shared.HttpRequest.Exception;
using System.Net;

namespace sh.be.tests.Storage
{
    public class HttpFileDownloadExternalTests
    {
        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("10.20.0.210")]
        [InlineData("172.16.0.1")]
        [InlineData("172.31.255.255")]
        [InlineData("192.168.1.1")]
        [InlineData("169.254.169.254")]
        [InlineData("100.64.0.1")]
        [InlineData("0.0.0.0")]
        [InlineData("224.0.0.1")]
        [InlineData("::1")]
        [InlineData("fe80::1")]
        [InlineData("fd00::1")]
        [InlineData("::ffff:10.0.0.1")]
        [InlineData("64:ff9b::a9fe:a9fe")]
        [InlineData("2002:0a00:0001::1")]
        [InlineData("::10.0.0.1")]
        [InlineData("192.0.0.8")]
        [InlineData("198.18.0.1")]
        public void IsPrivateAddress_BlocksInternalRanges(string ip)
        {
            Assert.True(HttpFileDownloadExternal.IsPrivateAddress(IPAddress.Parse(ip)));
        }

        [Theory]
        [InlineData("8.8.8.8")]
        [InlineData("172.32.0.1")]
        [InlineData("100.128.0.1")]
        [InlineData("192.169.0.1")]
        [InlineData("2001:4860:4860::8888")]
        [InlineData("64:ff9b::808:808")]
        [InlineData("2002:0808:0808::1")]
        public void IsPrivateAddress_AllowsPublicAddresses(string ip)
        {
            Assert.False(HttpFileDownloadExternal.IsPrivateAddress(IPAddress.Parse(ip)));
        }

        [Fact]
        public async Task Handler_RejectsPrivateHost_WithBlockedCode()
        {
            using var client = new HttpClient(HttpFileDownloadExternal.CreateHandler([]));
            var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("http://127.0.0.1:1/a.pdf"));
            var blocked = Assert.IsType<UserFriendlyException>(ex.InnerException);
            Assert.Equal(ErrorCodes.ConstructionErrorFileUrlBlocked, blocked.ErrorCode);
        }

        [Fact]
        public async Task Handler_TrustedHost_IsNotBlocked()
        {
            using var client = new HttpClient(HttpFileDownloadExternal.CreateHandler(["127.0.0.1"]));
            var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("http://127.0.0.1:1/a.pdf"));
            Assert.IsNotType<UserFriendlyException>(ex.InnerException);
        }
    }
}
