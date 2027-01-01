using AngleSharp.Dom;

using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.PublicWeb;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>
/// Une page de liste : les liens du même site qui contiennent le filtre, et la page suivante 3 fois au plus. Sans filtre, le groupe de
/// liens le plus nombreux d'une même forme est proposé, et essayé.
/// </summary>
internal sealed class HtmlListReader(SiteVisit visit) : ISourceListReader
{
    private const int MaxNextPages = 3;

    public string Mode => SourceModes.Html;

    public async Task<SourceListing> Read(SourceListRequest request, CancellationToken cancellationToken)
    {
        var list = new Uri(request.ListUrl);
        var links = new ListLinks(list, request.LinkFilter, cancellationToken);
        var seen = new HashSet<string>(StringComparer.Ordinal) { list.AbsoluteUri };
        var page = list;
        for (var pages = 0; pages <= MaxNextPages; pages++)
        {
            var answer = await visit.Get(page, cancellationToken);
            if (answer.Failure is { } failure)
            {
                // Les pages déjà lues comptent ; un refus, lui, arrête tout.
                if (pages > 0 && failure is not ("robots_forbidden" or "blocked"))
                {
                    break;
                }

                return new SourceListing([], failure);
            }

            using var document = HtmlPages.TryParse(answer.Body, answer.Charset, cancellationToken);
            if (document is null)
            {
                if (pages > 0)
                {
                    break;
                }

                return new SourceListing([], "unreadable");
            }

            // Une base trop longue, ou qui n'est pas une adresse publique, ne compte pas.
            var basis = SiteAddress.TryParse(document.QuerySelector("base[href]")?.GetAttribute("href")) is { } stated
                ? new Uri(stated.Url)
                : answer.Url;
            cancellationToken.ThrowIfCancellationRequested();
            var next = document.QuerySelector("link[rel~=next][href], a[rel~=next][href]");
            foreach (var anchor in document.QuerySelectorAll("a[href]").Where(a => a != next))
            {
                // Sans les chiffres : « il y a 3 jours » changerait chaque nuit, et la page serait relue pour rien.
                links.Add(anchor.GetAttribute("href"), basis, string.Concat(anchor.TextContent.Take(1_000).Where(c => !char.IsAsciiDigit(c))));
            }

            if (next is null
                || !Uri.TryCreate(basis, next.GetAttribute("href"), out var stepped)
                // « ftp:// » et les noms illisibles ne sont pas des pages.
                || SiteAddress.TryParse(stepped.AbsoluteUri) is null
                || !PublicWebClient.IsSameHost(list, stepped)
                || !seen.Add(stepped.AbsoluteUri))
            {
                break;
            }

            page = stepped;
        }

        var listing = links.ToListing();
        return string.IsNullOrEmpty(request.LinkFilter) ? Suggested(listing) : listing;
    }

    private static SourceListing Suggested(SourceListing listing)
    {
        var group = listing.Links
            .Select(link => (Link: link, Shape: Shape(new Uri(link).AbsolutePath)))
            .Where(found => found.Shape is not null)
            .GroupBy(found => found.Shape!, found => found.Link)
            .Where(shape => shape.Count() > 1)
            .MaxBy(shape => shape.Count());
        return group is null
            ? new SourceListing([])
            : new SourceListing([.. group], SuggestedLinkFilter: group.Key, Marks: listing.Marks);
    }

    // Le premier morceau du chemin (deux s'il commence par une langue), quand autre chose le suit : « /job/ », « /fr/emplois/ ».
    private static string? Shape(string path)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var kept = parts.Length > 2 && parts[0].Length == 2 ? 2 : 1;
        return parts.Length > kept ? $"/{string.Join('/', parts.Take(kept))}/" : null;
    }
}