using System.Net;
using System.Net.Http.Headers;
using System.Text;

using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;
using CvIa.Infrastructure.Shared.PublicWeb;

namespace CvIa.Infrastructure.JobOffers.Reading;

/// <summary>
/// UC-052 : lit une page publique d'offre. Contre la SSRF : chaque connexion résout le nom elle-même et refuse toute adresse non publique
/// (<see cref="PublicAddresses"/>), ce qui couvre aussi le rebinding DNS ; les redirections sont suivies à la main (5 au plus), chacune
/// normalisée à nouveau ; ni cookies, ni proxy ; ports 80 et 443 seulement ; 15 s et 2 Mo au plus ; HTML, texte ou PDF seulement.
/// </summary>
internal sealed class HttpJobOfferPageFetcher(IHttpClientFactory clients) : IJobOfferPageFetcher
{
    public const string ClientName = "job-offer-pages";
    public const int MaxBytes = 2 * 1024 * 1024;
    private const int MaxRedirects = 5;
    private static readonly TimeSpan TotalTimeout = TimeSpan.FromSeconds(15);

    public async Task<JobOfferPage> Fetch(string url, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TotalTimeout);
        try
        {
            var (bytes, mediaType, charset, page) = await Download(url, timeout.Token);
            var text = mediaType == "application/pdf"
                ? ReadPdf(bytes)
                : mediaType == "text/plain"
                    ? Decode(bytes, charset)
                    : PageText.FromHtml(Decode(bytes, charset));
            text = text.Length > JobOfferRules.MaxText ? text[..JobOfferRules.MaxText] : text;
            return text.Length < JobOfferRules.MinText ? throw new JobOfferLinkUnreadable() : new JobOfferPage(text, page);
        }
        catch (HttpRequestException exception) when (exception.InnerException is PublicWebHandler.AddressRefused)
        {
            throw new JobOfferLinkInvalid();
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException
            or InvalidDataException or UriFormatException && !cancellationToken.IsCancellationRequested)
        {
            throw new JobOfferLinkUnreadable();
        }
    }

    private async Task<(byte[] Bytes, string MediaType, string? Charset, string Page)> Download(string url, CancellationToken cancellationToken)
    {
        var client = clients.CreateClient(ClientName);
        var current = new Uri(JobOfferLinks.Normalize(url));
        for (var redirects = 0; ; redirects++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (IsRedirect(response.StatusCode))
            {
                if (redirects >= MaxRedirects || response.Headers.Location is null)
                {
                    throw new JobOfferLinkUnreadable();
                }

                current = new Uri(JobOfferLinks.Normalize(new Uri(current, response.Headers.Location).AbsoluteUri));
                continue;
            }

            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaxBytes)
            {
                throw new JobOfferLinkUnreadable();
            }

            var mediaType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
            if (mediaType is not ("text/html" or "application/xhtml+xml" or "text/plain" or "application/pdf"))
            {
                throw new JobOfferLinkUnreadable();
            }

            var bytes = await ReadAtMost(response.Content, cancellationToken);
            return (bytes, mediaType, response.Content.Headers.ContentType?.CharSet, current.AbsoluteUri);
        }
    }

    /// <summary>Un PDF abîmé ou piégé lève des erreurs de tout type : la page est alors illisible.</summary>
    private static string ReadPdf(byte[] bytes)
    {
        try
        {
            return PageText.FromPdf(bytes);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new JobOfferLinkUnreadable();
        }
    }

    private static bool IsRedirect(HttpStatusCode status) => (int)status is >= 300 and < 400 && status != HttpStatusCode.NotModified;

    private static async Task<byte[]> ReadAtMost(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxBytes)
            {
                throw new JobOfferLinkUnreadable();
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static string Decode(byte[] bytes, string? charset)
    {
        try
        {
            return (charset is null ? Encoding.UTF8 : Encoding.GetEncoding(charset.Trim('"'))).GetString(bytes);
        }
        catch (ArgumentException)
        {
            return Encoding.UTF8.GetString(bytes);
        }
    }

    /// <summary>Le gestionnaire du client nommé : la garde partagée des pages publiques.</summary>
    public static SocketsHttpHandler CreateHandler() => PublicWebHandler.Create();

    public static void Configure(HttpClient client)
    {
        client.Timeout = TotalTimeout;
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("CvIaOfferReader", "1.0"));
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,text/plain;q=0.9,application/pdf;q=0.8");
        client.MaxResponseContentBufferSize = MaxBytes;
    }
}