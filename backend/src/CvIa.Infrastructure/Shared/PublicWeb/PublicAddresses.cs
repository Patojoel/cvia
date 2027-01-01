using System.Net;
using System.Net.Sockets;

namespace CvIa.Infrastructure.Shared.PublicWeb;

/// <summary>
/// UC-052 et UC-119, contre la falsification de requêtes côté serveur (SSRF) : seule une adresse publique se joint. Refusées : bouclage, réseaux
/// privés, lien local (dont 169.254.169.254, les métadonnées du cloud), partage d'opérateur (100.64/10), multidiffusion, documentation,
/// réservées, et en IPv6 les adresses locales uniques, de lien, mappées ou traduites d'une IPv4 refusée.
/// </summary>
internal static class PublicAddresses
{
    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            return IsPublic(address.MapToIPv4());
        }

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsPublicV4(address.GetAddressBytes()),
            AddressFamily.InterNetworkV6 => IsPublicV6(address),
            _ => false,
        };
    }

    private static bool IsPublicV4(byte[] b) => !(
        b[0] == 0                                        // 0.0.0.0/8
        || b[0] == 10                                    // 10/8
        || b[0] == 127                                   // bouclage
        || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)    // 100.64/10
        || (b[0] == 169 && b[1] == 254)                  // lien local, métadonnées
        || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)     // 172.16/12
        || (b[0] == 192 && b[1] == 0 && b[2] is 0 or 2)  // 192.0.0/24, 192.0.2/24
        || (b[0] == 192 && b[1] == 88 && b[2] == 99)     // 6to4 relais
        || (b[0] == 192 && b[1] == 168)                  // 192.168/16
        || (b[0] == 198 && b[1] is 18 or 19)             // 198.18/15
        || (b[0] == 198 && b[1] == 51 && b[2] == 100)    // documentation
        || (b[0] == 203 && b[1] == 0 && b[2] == 113)     // documentation
        || b[0] >= 224);                                 // multidiffusion, réservé, diffusion

    private static bool IsPublicV6(IPAddress address)
    {
        if (IPAddress.IPv6Loopback.Equals(address) || IPAddress.IPv6None.Equals(address)
            || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast || address.IsIPv6UniqueLocal)
        {
            return false;
        }

        var b = address.GetAddressBytes();
        var nat64 = b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B;   // 64:ff9b::/96
        var sixToFour = b[0] == 0x20 && b[1] == 0x02;                               // 2002::/16
        var teredo = b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && b[3] == 0x00;  // 2001::/32
        var documentation = b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8;
        documentation |= b[0] == 0x3F && b[1] == 0xFF && (b[2] & 0xF0) == 0;        // 3fff::/20
        var identifiers = b[0] == 0x20 && b[1] == 0x01 && b[2] == 0 && (b[3] & 0xF0) == 0x20; // 2001:20::/28
        var compatible = b.Take(12).All(x => x == 0);                               // ::a.b.c.d
        return !(nat64 || sixToFour || teredo || documentation || identifiers || compatible) && (b[0] & 0xE0) == 0x20; // 2000::/3 seul routable
    }
}