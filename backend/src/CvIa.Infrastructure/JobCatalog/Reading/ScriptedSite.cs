using System.Globalization;
using System.Net;
using System.Text;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>
/// Development et Test : les sites inventés <c>*.exemple.test</c> des données de démonstration, sans réseau. Toute autre adresse passe à la
/// lecture ordinaire. <c>rive-sud-emplois</c> a une liste vide : son essai ne lit rien. Jamais branché en production.
/// </summary>
internal sealed class ScriptedSite(HttpMessageHandler web) : DelegatingHandler(web)
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!;
        if (!url.Host.EndsWith(".exemple.test", StringComparison.Ordinal))
        {
            return base.SendAsync(request, cancellationToken);
        }

        var origin = $"{url.Scheme}://{url.Authority}";
        var links = url.Host.StartsWith("rive-sud", StringComparison.Ordinal) ? [] : new[] { 1, 2 };
        var path = url.AbsolutePath;
        var (type, body) = path switch
        {
            "/robots.txt" => ("text/plain", "User-agent: *\nDisallow: /prive\n"),
            _ when path.EndsWith(".xml", StringComparison.Ordinal) => ("application/rss+xml", "<rss><channel>"
                + string.Concat(links.Select(n => $"<item><link>{origin}/annonces/{Number(n)}</link></item>")) + "</channel></rss>"),
            _ when path.StartsWith("/annonces/", StringComparison.Ordinal) => ("text/html", Posting(path.EndsWith('1'))),
            _ => ("text/html", "<html><body>" + string.Concat(links.Select(n => $"<a href=\"/annonces/{Number(n)}\">Offre</a>"))
                + "</body></html>"),
        };
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, type) });
    }

    private static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static string Posting(bool first) => $"""
        <html><body><h1>{(first ? "Comptable" : "Vendeuse")}</h1><p>Offre d'emploi (exemple inventé)</p>
        <p>Entreprise : Exemple SARL</p><p>Lieu : Douala</p><p>Contrat : CDI</p><p>Publié il y a 2 jours</p>
        <ul><li>- Tenir la caisse</li></ul></body></html>
        """;
}