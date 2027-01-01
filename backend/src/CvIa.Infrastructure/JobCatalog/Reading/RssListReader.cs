using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>Un flux RSS (<c>item/link</c>) ou Atom (<c>entry/link</c>).</summary>
internal sealed class RssListReader(SiteVisit visit) : ISourceListReader
{
    public string Mode => SourceModes.Rss;

    public async Task<SourceListing> Read(SourceListRequest request, CancellationToken cancellationToken)
    {
        var list = new Uri(request.ListUrl);
        var answer = await visit.Get(list, cancellationToken);
        if (answer.Failure is not null)
        {
            return new SourceListing([], answer.Failure);
        }

        var links = new ListLinks(list, request.LinkFilter, cancellationToken);
        var isRead = XmlDocuments.TryRead(
            answer.Body,
            ["item", "entry"],
            item => links.Add(
                item.Name == "item" ? item.Child("link") ?? item.Child("guid") : item.Href,
                answer.Url,
                item.Child("title"),
                item.Child("pubDate") ?? item.Child("updated")),
            cancellationToken);
        if (!isRead)
        {
            return new SourceListing([], "unreadable");
        }

        return links.ToListing();
    }
}