using System.Net;
using Escape_room.Security;
using Escape_room.Services;

namespace Escape_room.Tests
{
    public class RemoteImageServiceTests
    {
        [Theory]
        [InlineData("127.0.0.1")]          // this machine
        [InlineData("10.1.2.3")]           // private
        [InlineData("172.20.0.5")]         // private (Docker networks)
        [InlineData("192.168.1.10")]       // home router range
        [InlineData("169.254.169.254")]    // cloud metadata
        [InlineData("100.100.1.1")]        // carrier-grade NAT
        [InlineData("0.0.0.0")]
        [InlineData("224.0.0.1")]          // multicast
        [InlineData("::1")]
        [InlineData("fd12:3456::1")]       // unique local
        [InlineData("fe80::1")]            // link-local
        [InlineData("::ffff:127.0.0.1")]   // IPv4 loopback hidden in IPv6
        [InlineData("2002:c0a8:0101::1")]  // 6to4 wrapping 192.168.1.1
        [InlineData("64:ff9b::a00:1")]     // NAT64 wrapping 10.0.0.1
        [InlineData("64:ff9b:1::a00:1")]   // local-use NAT64
        [InlineData("2001:0:4136:e378::1")] // Teredo
        [InlineData("::7f00:1")]           // IPv4-compatible 127.0.0.1
        public void BlocksInternalAddresses(string ip) => Assert.False(NetworkGuard.IsPublic(IPAddress.Parse(ip)));

        [Theory]
        [InlineData("8.8.8.8")]
        [InlineData("151.101.1.140")]
        [InlineData("2606:4700:4700::1111")]
        public void AllowsPublicAddresses(string ip) => Assert.True(NetworkGuard.IsPublic(IPAddress.Parse(ip)));

        [Theory]
        [InlineData("http://example.com/a.png")]          // not https
        [InlineData("https://example.com:8443/a.png")]    // other port
        [InlineData("https://user:pass@example.com/a.png")]
        [InlineData("ftp://example.com/a.png")]
        [InlineData("file:///etc/passwd")]
        [InlineData("not a link")]
        [InlineData("")]
        public void RejectsUnsafeLinks(string url) => Assert.Null(RemoteImageService.ParseUrl(url));

        [Fact]
        public void AcceptsPlainHttpsLink() => Assert.NotNull(RemoteImageService.ParseUrl("https://upload.wikimedia.org/a.png"));
    }
}
