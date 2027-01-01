using System.Globalization;

using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Infrastructure.Shared.PublicWeb;

using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary><c>Failure</c> : pourquoi la page n'a pas été lue (un code), sinon <c>null</c>.</summary>
internal sealed record SiteAnswer(Uri Url, byte[] Body, string? MediaType, string? Charset, string? Failure);

/// <summary>
/// UC-120 R2 et R3 : la visite d'un site. robots.txt est relu pour chaque hôte et jugé sur chaque adresse, redirection comprise ; une page
/// à la fois, avec le délai que le site demande, sinon le nôtre. Vit le temps d'une tâche (portée).
/// La nuit (<see cref="ISiteCourtesy"/>), un long délai est attendu et le droit de lire est redemandé avant chaque demande.
/// </summary>
internal sealed class SiteVisit(PublicWebClient web, IRobotsFile robots, IOptions<JobCatalogOptions> options, TimeProvider clock) : ISiteCourtesy
{
    private static readonly TimeSpan LongestDelay = TimeSpan.FromSeconds(60);

    /// <summary>Au-delà, la durée d'une source n'y suffirait pas.</summary>
    private static readonly TimeSpan LongestNightDelay = TimeSpan.FromMinutes(5);

    /// <summary>Un site peut inventer des sous-domaines sans fin, chacun avec son robots.txt.</summary>
    private const int MaxHosts = 20;

    private readonly Dictionary<string, SiteRobots> _hosts = new(StringComparer.OrdinalIgnoreCase);
    private DateTimeOffset? _lastPage;
    private Func<CancellationToken, Task<bool>>? _isStillAllowed;

    public void AtNight(Func<CancellationToken, Task<bool>> isStillAllowed)
    {
        _isStillAllowed = isStillAllowed;
        // La liste vient d'être lue par une autre visite : la première page attend aussi.
        _lastPage ??= clock.GetUtcNow();
    }

    public Task<SiteAnswer> Get(Uri url, CancellationToken cancellationToken) =>
        Read(url, PublicWebClient.MaxBytes, jsonBody: null, cancellationToken);

    public Task<SiteAnswer> GetSitemap(Uri url, CancellationToken cancellationToken) =>
        Read(url, PublicWebClient.MaxSitemapBytes, jsonBody: null, cancellationToken);

    public Task<SiteAnswer> Post(Uri url, string jsonBody, CancellationToken cancellationToken) =>
        Read(url, PublicWebClient.MaxBytes, jsonBody, cancellationToken);

    private async Task<SiteAnswer> Read(Uri url, int maxBytes, string? jsonBody, CancellationToken cancellationToken)
    {
        try
        {
            if (!_hosts.ContainsKey(HostOf(url)))
            {
                await Wait(DefaultDelay, cancellationToken);
            }

            var (failure, delay) = await Judge(url, cancellationToken);
            if (failure is not null)
            {
                return Failed(url, failure);
            }

            await Wait(delay, cancellationToken);

            if (_isStillAllowed is not null && !await _isStillAllowed(cancellationToken))
            {
                return Failed(url, "source_stopped");
            }

            string? refusal = null;
            var response = await web.Send(
                new PublicWebRequest(url, maxBytes, jsonBody, async (next, token) => (refusal = (await Judge(next, token)).Failure) is null),
                cancellationToken);
            _lastPage = clock.GetUtcNow();
            return (int?)response?.Status switch
            {
                null => Failed(url, refusal ?? "unreachable"),
                401 or 403 or 451 => Failed(url, "blocked"),
                404 or 410 => Failed(url, "not_found"),
                < 200 or >= 300 => Failed(url, "unreachable"),
                // L'adresse d'arrivée est recopiée devant chaque lien de la page.
                _ when response.Url.AbsoluteUri.Length > SiteAddress.MaxLength => Failed(url, "link_invalid"),
                _ when response.IsTruncated => Failed(url, "too_large"),
                // Ni PDF, ni image, ni autre fichier.
                _ when !IsText(response.MediaType) => Failed(url, "unreadable"),
                _ => new SiteAnswer(response.Url, response.Body, response.MediaType, response.Charset, null),
            };
        }
        catch (Exception error) when (error is PublicWebHandler.AddressRefused or JobSourceLinkInvalid)
        {
            return Failed(url, "link_invalid");
        }
    }

    public bool IsForbidden(string url) =>
        new Uri(url) is var page
        && _hosts.TryGetValue(HostOf(page), out var host)
        && host.Check(page).Verdict == RobotsVerdicts.Forbidden;

    private TimeSpan DefaultDelay => TimeSpan.FromSeconds(options.Value.DefaultDelaySeconds);

    private async Task Wait(TimeSpan delay, CancellationToken cancellationToken)
    {
        if (_lastPage is { } last && last + delay - clock.GetUtcNow() is var wait && wait > TimeSpan.Zero)
        {
            await Task.Delay(wait, clock, cancellationToken);
        }
    }

    private static string HostOf(Uri url) => string.Create(CultureInfo.InvariantCulture, $"{url.Scheme}://{url.Authority}");

    private async Task<(string? Failure, TimeSpan Delay)> Judge(Uri url, CancellationToken cancellationToken)
    {
        var name = HostOf(url);
        if (!_hosts.TryGetValue(name, out var host))
        {
            if (_hosts.Count == MaxHosts)
            {
                return ("unreachable", default);
            }

            _hosts[name] = host = SiteRobots.Of(await robots.Read(url, cancellationToken));
            // La première page suit son robots.txt ; ceux des sous-domaines, eux, comptent comme des pages.
            _lastPage = _hosts.Count > 1 ? clock.GetUtcNow() : _lastPage;
        }

        var check = host.Check(url);
        if (check.Verdict != RobotsVerdicts.Allowed)
        {
            return (check.Verdict == RobotsVerdicts.Forbidden ? "robots_forbidden" : "unreachable", default);
        }

        var delay = TimeSpan.FromSeconds(Math.Max(options.Value.DefaultDelaySeconds, check.DelaySeconds ?? 0));
        // Un essai ne peut pas tenir la file : un délai plus long attendra la nuit.
        return delay > (_isStillAllowed is null ? LongestDelay : LongestNightDelay) ? ("delay_too_long", default) : (null, delay);
    }

    private static bool IsText(string? mediaType) =>
        mediaType is null
        || mediaType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
        || mediaType.Contains("xml", StringComparison.OrdinalIgnoreCase)
        || mediaType.Contains("json", StringComparison.OrdinalIgnoreCase)
        || mediaType.Contains("gzip", StringComparison.OrdinalIgnoreCase)
        || mediaType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase);

    private static SiteAnswer Failed(Uri url, string failure) => new(url, [], null, null, failure);
}