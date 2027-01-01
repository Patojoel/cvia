using System.Globalization;

using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.PublicWeb;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>Les liens d'annonces gardés d'une liste : publics, du même site que la liste, contenant le filtre, une fois chacun.</summary>
internal sealed class ListLinks(Uri list, string? linkFilter, CancellationToken cancellationToken)
{
    private const int MaxLinks = 5_000;

    private const int MaxMarkText = 300;

    /// <summary>En caractères d'adresses regardées. Au-delà, la page est faite pour nous occuper : le reste n'est pas regardé.</summary>
    private const int MaxWork = 20_000_000;

    private readonly List<string> _links = [];
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ListMark> _marks = new(StringComparer.Ordinal);
    private int _work;

    public void Add(string? href, Uri basis, string? text = null, string? date = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_links.Count >= MaxLinks || _work >= MaxWork || string.IsNullOrWhiteSpace(href) || href.Length > SiteAddress.MaxLength)
        {
            return;
        }

        _work += basis.AbsoluteUri.Length + href.Length;
        if (Uri.TryCreate(basis, href.Trim(), out var absolute)
            && SiteAddress.TryParse(absolute.GetLeftPart(UriPartial.Query)) is { } address
            && PublicWebClient.IsSameHost(list, new Uri(address.Url))
            && address.Url != list.AbsoluteUri
            // Un simple « contient » : le filtre n'est jamais une expression régulière.
            && (string.IsNullOrEmpty(linkFilter) || address.Url.Contains(linkFilter, StringComparison.OrdinalIgnoreCase))
            && _seen.Add(address.Url))
        {
            _links.Add(address.Url);
            _marks[address.Url] = new ListMark(SourceText.Clean(text, MaxMarkText) ?? "", Day(date));
        }
    }

    public SourceListing ToListing() => new(_links, Marks: _marks);

    private static DateOnly? Day(string? date) =>
        DateTimeOffset.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
        && at.Year is >= 2000 and <= 2100
            ? DateOnly.FromDateTime(at.UtcDateTime)
            : null;
}