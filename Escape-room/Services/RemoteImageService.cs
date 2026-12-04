using System.Net;
using System.Net.Sockets;
using Escape_room.Security;

namespace Escape_room.Services
{
    // Downloads a picture from a link an author pasted, so it can be checked and re-encoded like an upload.
    // The picture is then served from our own site: hotlinking would break the CSP and show players' IPs to other sites.
    public class RemoteImageService(IHttpClientFactory factory) : IRemoteImageService
    {
        public const string ClientName = "remote-images";
        public const int MaxUrlLength = 2000;

        // Only https on the default port, no "user:password@" part.
        public static Uri? ParseUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url) || url.Length > MaxUrlLength) return null;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return null;
            if (uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length > 0) return null;
            return uri;
        }

        public async Task<(byte[]? Bytes, string? Error)> FetchAsync(string url, CancellationToken ct)
        {
            var uri = ParseUrl(url);
            if (uri == null) return (null, "Paste a full https:// link to a picture.");

            try
            {
                var client = factory.CreateClient(ClientName);
                using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!response.IsSuccessStatusCode) return (null, $"That link didn't return a picture (HTTP {(int)response.StatusCode}).");
                if (response.Content.Headers.ContentLength > ImageStorageService.MaxBytes) return (null, "The picture at that link is bigger than 5 MB.");

                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                int read;
                while ((read = await stream.ReadAsync(chunk, ct)) > 0)
                {
                    buffer.Write(chunk, 0, read);
                    if (buffer.Length > ImageStorageService.MaxBytes) return (null, "The picture at that link is bigger than 5 MB.");
                }
                return (buffer.ToArray(), null);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException)
            {
                // Same message for blocked, unreachable and slow addresses, so the form can't be used to map the network.
                return (null, "Couldn't download a picture from that link. Check that it opens in your browser.");
            }
        }

        // Used as the HTTP handler's ConnectCallback: every connection, including after redirects, is checked here,
        // at connect time, so DNS tricks (rebinding) can't swap in a private address after validation.
        public static async ValueTask<Stream> ConnectToPublicAddressAsync(SocketsHttpConnectionContext context, CancellationToken ct)
        {
            if (context.DnsEndPoint.Port != 443) throw new HttpRequestException("Only port 443 is allowed.");
            var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
            if (addresses.Length == 0 || !addresses.All(NetworkGuard.IsPublic))
                throw new HttpRequestException("Address not allowed.");

            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    }
}
