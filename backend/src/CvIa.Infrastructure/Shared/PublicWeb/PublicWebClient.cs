using System.Net;
using System.Text;

using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.Shared.PublicWeb;

/// <summary><c>Body</c> : le contenu d'une réponse 2xx, coupé à la taille demandée ; vide sinon. <c>Url</c> : l'adresse d'arrivée.</summary>
internal sealed record PublicWebResponse(
    HttpStatusCode Status, byte[] Body, bool IsTruncated, Uri Url, string? MediaType = null, string? Charset = null);

/// <summary>
/// Ce qui est demandé à un site. <c>JsonBody</c> : envoyé en <c>POST</c>, à cette seule adresse, aucune redirection n'est suivie.
/// <c>MayFollow</c> : juge l'adresse d'arrivée d'une redirection avant de la demander.
/// </summary>
internal sealed record PublicWebRequest(
    Uri Url, int MaxBytes, string? JsonBody = null, Func<Uri, CancellationToken, Task<bool>>? MayFollow = null);

/// <summary>
/// UC-119 : la lecture des sites publics. 3 redirections au plus et sur le même site, 15 secondes en tout, 2 Mo au plus. La garde des
/// adresses est celle du gestionnaire (<see cref="PublicWebHandler"/>).
/// </summary>
internal sealed class PublicWebClient(IHttpClientFactory clients, TimeProvider clock)
{
    public const string ClientName = "public-web";
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>Un sitemap seulement, une fois décompressé.</summary>
    public const int MaxSitemapBytes = 20 * 1024 * 1024;
    private const int MaxRedirects = 3;
    private static readonly TimeSpan TotalTimeout = TimeSpan.FromSeconds(15);

    public static void Configure(HttpClient client, string contact)
    {
        // La durée est bornée par la demande entière, redirections et lecture comprises.
        client.Timeout = Timeout.InfiniteTimeSpan;
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", $"{RobotsCheck.Agent}/1.0 (+{contact})");
    }

    /// <returns><c>null</c> : silence, coupure, délai dépassé, ou redirection de trop ou hors du site.</returns>
    /// <exception cref="PublicWebHandler.AddressRefused">L'adresse n'est pas publique.</exception>
    public Task<PublicWebResponse?> Get(Uri url, int maxBytes, CancellationToken cancellationToken) =>
        Send(new PublicWebRequest(url, Math.Min(maxBytes, MaxBytes)), cancellationToken);

    /// <returns>Comme <see cref="Get"/>.</returns>
    public async Task<PublicWebResponse?> Send(PublicWebRequest request, CancellationToken cancellationToken)
    {
        using var deadline = new CancellationTokenSource(TotalTimeout, clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        try
        {
            return await Follow(request with { MaxBytes = Math.Min(request.MaxBytes, MaxSitemapBytes) }, linked.Token);
        }
        catch (HttpRequestException error) when (error.InnerException is PublicWebHandler.AddressRefused refused)
        {
            throw refused;
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or IOException or InvalidDataException
            or UriFormatException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<PublicWebResponse?> Follow(PublicWebRequest wanted, CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(ClientName);
        var current = wanted.Url;
        for (var redirects = 0; ; redirects++)
        {
            using var request = new HttpRequestMessage(wanted.JsonBody is null ? HttpMethod.Get : HttpMethod.Post, current);
            if (wanted.JsonBody is { } body)
            {
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                request.Headers.Accept.ParseAdd("application/json");
            }

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } location)
            {
                // Le corps d'une demande ne part pas ailleurs qu'à l'adresse prévue.
                if (redirects >= MaxRedirects || wanted.JsonBody is not null
                    || !Uri.TryCreate(current, location, out var next) || !IsSameSite(current, wanted.Url, next)
                    || (wanted.MayFollow is { } mayFollow && !await mayFollow(next, cancellationToken)))
                {
                    return null;
                }

                current = next;
                continue;
            }

            if (!response.IsSuccessStatusCode)
            {
                return new PublicWebResponse(response.StatusCode, [], IsTruncated: false, current);
            }

            var (content, isTruncated) = await ReadAtMost(response.Content, wanted.MaxBytes, cancellationToken);
            var type = response.Content.Headers.ContentType;
            return new PublicWebResponse(response.StatusCode, content, isTruncated, current, type?.MediaType, type?.CharSet);
        }
    }

    // Le même hôte, avec ou sans « www », ou l'un de ses sous-domaines ; jamais de « https » vers « http ».
    private static bool IsSameSite(Uri current, Uri from, Uri to) =>
        (to.Scheme == Uri.UriSchemeHttps || (to.Scheme == Uri.UriSchemeHttp && current.Scheme == Uri.UriSchemeHttp)) && IsSameHost(from, to);

    internal static bool IsSameHost(Uri from, Uri to)
    {
        var site = Bare(from.IdnHost);
        var target = Bare(to.IdnHost);
        return target == site || target.EndsWith($".{site}", StringComparison.Ordinal);

        static string Bare(string host)
        {
            var name = host.TrimEnd('.').ToLowerInvariant();
            return name.StartsWith("www.", StringComparison.Ordinal) ? name[4..] : name;
        }
    }

    private static async Task<(byte[] Body, bool IsTruncated)> ReadAtMost(
        HttpContent content, int maxBytes, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[81_920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            var room = maxBytes - (int)buffer.Length;
            buffer.Write(chunk, 0, Math.Min(read, room));
            if (read > room)
            {
                return (buffer.ToArray(), true);
            }
        }

        return (buffer.ToArray(), false);
    }
}