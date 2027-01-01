using System.Net;
using System.Net.Sockets;

namespace CvIa.Infrastructure.Shared.PublicWeb;

/// <summary>
/// UC-052 et UC-119, contre la SSRF : chaque connexion résout le nom elle-même et refuse toute adresse non publique
/// (<see cref="PublicAddresses"/>), ce qui couvre aussi le rebinding DNS ; ports 80 et 443 seulement ; ni redirection automatique, ni
/// cookie, ni proxy.
/// </summary>
internal static class PublicWebHandler
{
    public static SocketsHttpHandler Create() => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(8),
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        ConnectCallback = ConnectToPublicAddress,
    };

    private static async ValueTask<Stream> ConnectToPublicAddress(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        if (context.DnsEndPoint.Port is not (80 or 443))
        {
            throw new AddressRefused();
        }

        var host = context.DnsEndPoint.Host;
        var addresses = IPAddress.TryParse(host.Trim('[', ']'), out var literal)
            ? [literal]
            : await Dns.GetHostAddressesAsync(host, cancellationToken);
        if (addresses.Length == 0 || !addresses.All(PublicAddresses.IsPublic))
        {
            throw new AddressRefused();
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>L'adresse jointe n'est pas publique : la demande est refusée, sans dire laquelle.</summary>
    internal sealed class AddressRefused() : IOException("Adresse non publique refusée.");
}