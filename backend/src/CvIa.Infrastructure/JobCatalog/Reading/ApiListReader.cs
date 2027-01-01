using System.Text.Json;
using System.Text.RegularExpressions;

using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>
/// Les logiciels de recrutement que des employeurs partagent : Workday, Oracle et Workable. Le corps d'une demande n'est envoyé qu'à
/// l'adresse de la liste, et doit être un JSON valable. Première page seulement.
/// </summary>
internal sealed partial class ApiListReader(SiteVisit visit) : ISourceListReader
{
    private const string WorkdayBody = """{"appliedFacets":{},"limit":20,"offset":0,"searchText":""}""";

    private const string WorkableBody = """{"query":"","location":[],"department":[],"worktype":[],"remote":[]}""";

    public string Mode => SourceModes.Api;

    public async Task<SourceListing> Read(SourceListRequest request, CancellationToken cancellationToken)
    {
        var list = new Uri(request.ListUrl);
        var platform = request.Platform ?? "";
        bool Is(string name) => platform.Contains(name, StringComparison.OrdinalIgnoreCase);

        if (Is("workday"))
        {
            // .../wday/cxs/{locataire}/{site}/jobs : les annonces sont sous /{site}.
            var parts = list.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            return parts is ["wday", "cxs", _, var site, "jobs"]
                ? await Post(list, request, WorkdayBody, "jobPostings", "externalPath", path => $"/{site}{path}", cancellationToken)
                : new SourceListing([], "link_invalid");
        }

        if (Is("workable"))
        {
            var account = WorkableAccount().Match(list.AbsolutePath);
            return account.Success
                ? await Post(
                    list, request, WorkableBody, "results", "shortcode",
                    code => $"/{account.Groups[1].Value}/j/{Uri.EscapeDataString(code)}/", cancellationToken)
                : new SourceListing([], "link_invalid");
        }

        return Is("oracle") ? await Oracle(list, request, cancellationToken) : new SourceListing([], "platform_unknown");
    }

    private async Task<SourceListing> Post(
        Uri list, SourceListRequest request, string usualBody, string array, string field, Func<string, string> path,
        CancellationToken cancellationToken)
    {
        var body = request.RequestBody ?? usualBody;
        if (!IsJson(body))
        {
            return new SourceListing([], "request_body_invalid");
        }

        var answer = await visit.Post(list, body, cancellationToken);
        return Links(
            list, request.LinkFilter, answer,
            root => root.GetProperty(array).EnumerateArray()
                .Where(item => Text(item, field) is not null)
                .Select(item => new Found(path(Text(item, field)!), Text(item, "title"), Text(item, "published"))),
            cancellationToken);
    }

    private async Task<SourceListing> Oracle(Uri list, SourceListRequest request, CancellationToken cancellationToken)
    {
        var site = OracleSite().Match(Uri.UnescapeDataString(list.Query));
        if (!site.Success)
        {
            return new SourceListing([], "link_invalid");
        }

        var answer = await visit.Get(list, cancellationToken);
        return Links(
            list, request.LinkFilter, answer,
            root => root.GetProperty("items").EnumerateArray()
                .SelectMany(item => item.GetProperty("requisitionList").EnumerateArray())
                .Where(job => Text(job, "Id") is not null)
                .Select(job => new Found(
                    $"/hcmUI/CandidateExperience/en/sites/{site.Groups[1].Value}/job/{Uri.EscapeDataString(Text(job, "Id")!)}",
                    Text(job, "Title"),
                    Text(job, "PostedDate"))),
            cancellationToken);
    }

    // Le titre et la date que la liste donne ; « il y a 3 jours » (Workday) changerait chaque nuit et n'est pas repris.
    private sealed record Found(string Path, string? Title, string? Date);

    private static SourceListing Links(
        Uri list, string? linkFilter, SiteAnswer answer, Func<JsonElement, IEnumerable<Found>> paths, CancellationToken cancellationToken)
    {
        if (answer.Failure is not null)
        {
            return new SourceListing([], answer.Failure);
        }

        try
        {
            using var document = JsonDocument.Parse(answer.Body);
            var links = new ListLinks(list, linkFilter, cancellationToken);
            foreach (var (path, title, date) in paths(document.RootElement))
            {
                // Toujours sur l'hôte de la liste : la réponse ne choisit pas le site.
                links.Add($"{list.Scheme}://{list.Authority}{(path.StartsWith('/') ? path : "/" + path)}", list, title, date);
            }

            return links.ToListing();
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return new SourceListing([], "unreadable");
        }
    }

    private static string? Text(JsonElement item, string field) =>
        !item.TryGetProperty(field, out var value) ? null
        : value.ValueKind == JsonValueKind.String ? value.GetString()
        : value.ValueKind == JsonValueKind.Number ? value.GetRawText()
        : null;

    private static bool IsJson(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    [GeneratedRegex(@"^/api/v\d+/accounts/([A-Za-z0-9_-]{1,100})/jobs$")]
    private static partial Regex WorkableAccount();

    [GeneratedRegex(@"siteNumber=([A-Za-z0-9_-]{1,100})")]
    private static partial Regex OracleSite();
}