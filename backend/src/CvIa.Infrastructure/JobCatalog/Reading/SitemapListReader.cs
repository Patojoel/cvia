using System.IO.Compression;

using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.PublicWeb;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>Un sitemap, ou l'index de ses sitemaps (même site), compressé ou non : 10 fichiers au plus, chacun lu une fois.</summary>
internal sealed class SitemapListReader(SiteVisit visit) : ISourceListReader
{
    private const int MaxFiles = 10;

    public string Mode => SourceModes.Sitemap;

    public async Task<SourceListing> Read(SourceListRequest request, CancellationToken cancellationToken)
    {
        var list = new Uri(request.ListUrl);
        var links = new ListLinks(list, request.LinkFilter, cancellationToken);
        var waiting = new Queue<Uri>([list]);
        var seen = new HashSet<string>(StringComparer.Ordinal) { list.AbsoluteUri };
        for (var files = 0; files < MaxFiles && waiting.TryDequeue(out var file); files++)
        {
            var answer = await visit.GetSitemap(file, cancellationToken);
            var (content, failure) = answer.Failure is null ? Decompressed(answer.Body, cancellationToken) : (null, answer.Failure);
            var isRead = content is not null && XmlDocuments.TryRead(content, ["url", "sitemap"], Found, cancellationToken);
            if (!isRead)
            {
                return new SourceListing([], failure ?? "unreadable");
            }

            void Found(XmlItem item)
            {
                var location = item.Child("loc")?.Trim();
                if (item.Name == "url" && item.Root != "sitemapindex")
                {
                    links.Add(location, answer.Url, date: item.Child("lastmod"));
                }
                else if (item.Name == "sitemap"
                    && item.Root == "sitemapindex"
                    && seen.Count <= MaxFiles
                    && Uri.TryCreate(location, UriKind.Absolute, out var child)
                    && SiteAddress.TryParse(child.AbsoluteUri) is not null
                    && PublicWebClient.IsSameHost(list, child)
                    && seen.Add(child.AbsoluteUri))
                {
                    waiting.Enqueue(child);
                }
            }
        }

        return links.ToListing();
    }

    // Un « .gz » servi tel quel : décompressé ici, sans jamais dépasser la borne.
    private static (byte[]? Content, string? Failure) Decompressed(byte[] body, CancellationToken cancellationToken)
    {
        if (body is not [0x1f, 0x8b, ..])
        {
            return (body, null);
        }

        try
        {
            using var gzip = new GZipStream(new MemoryStream(body), CompressionMode.Decompress);
            using var content = new MemoryStream();
            var chunk = new byte[81_920];
            int read;
            while ((read = gzip.Read(chunk, 0, chunk.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (content.Length + read > PublicWebClient.MaxSitemapBytes)
                {
                    return (null, "too_large");
                }

                content.Write(chunk, 0, read);
            }

            return (content.ToArray(), null);
        }
        catch (InvalidDataException)
        {
            return (null, "unreadable");
        }
    }
}