using System.Net;
using System.Net.Sockets;

namespace Escape_room.Security
{
    // Decides which addresses the server may connect to when it downloads a picture from a link.
    // Only the public internet: never this machine, the local network, cloud metadata (169.254.169.254) or
    // reserved ranges, so a pasted link can't be used to probe or attack internal services (SSRF).
    public static class NetworkGuard
    {
        public static bool IsPublic(IPAddress ip)
        {
            if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();

            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                var b = ip.GetAddressBytes();
                return !(b[0] == 0                                   // "this network"
                    || b[0] == 10                                    // private
                    || b[0] == 127                                   // loopback
                    || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)    // carrier-grade NAT
                    || (b[0] == 169 && b[1] == 254)                  // link-local, cloud metadata
                    || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)     // private
                    || (b[0] == 192 && b[1] == 0 && b[2] == 0)       // IETF protocol assignments
                    || (b[0] == 192 && b[1] == 0 && b[2] == 2)       // documentation
                    || (b[0] == 192 && b[1] == 168)                  // private
                    || (b[0] == 198 && (b[1] == 18 || b[1] == 19))   // benchmarking
                    || (b[0] == 198 && b[1] == 51 && b[2] == 100)    // documentation
                    || (b[0] == 203 && b[1] == 0 && b[2] == 113)     // documentation
                    || b[0] >= 224);                                 // multicast, reserved, broadcast
            }

            if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            {
                var b = ip.GetAddressBytes();
                return !(IPAddress.IPv6Loopback.Equals(ip) || IPAddress.IPv6Any.Equals(ip)
                    || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast
                    || (b[0] & 0xFE) == 0xFC                         // unique local fc00::/7
                    || (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8) // documentation 2001:db8::/32
                    || (b[0] == 0x20 && b[1] == 0x02)                // 6to4 can wrap any IPv4, including private ones
                    || (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B) // NAT64 64:ff9b::/96 and 64:ff9b:1::/48
                    || (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && b[3] == 0x00) // Teredo 2001::/32 also wraps IPv4
                    || b.AsSpan(0, 12).IndexOfAnyExcept((byte)0) < 0);  // IPv4-compatible ::a.b.c.d (deprecated)
            }

            return false;
        }
    }
}
