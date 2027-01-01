using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;

using CvIa.Application.Ai.Ports;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>Des sites inventés, par adresse entière. robots.txt autorise tout quand il n'est pas donné.</summary>
internal sealed class NightSite : HttpMessageHandler
{
    public ConcurrentDictionary<string, string> Pages { get; } = [];

    /// <summary>Les demandes, robots.txt compris.</summary>
    public ConcurrentQueue<string> Requests { get; } = [];

    public ConcurrentDictionary<string, HttpStatusCode> Answers { get; } = [];

    public Func<string, CancellationToken, Task>? OnRequest { get; set; }

    public int Asked(string url) => Requests.Count(request => request == url);

    /// <summary>Un flux RSS de ces annonces, chacune avec le titre que la liste en donne.</summary>
    public void Feed(string host, params (string Path, string Title)[] items) => Pages[$"https://{host}/jobs.xml"] =
        "<rss><channel>" + string.Concat(items.Select(item =>
            $"<item><link>https://{host}{item.Path}</link><title>{item.Title}</title></item>")) + "</channel></rss>";

    /// <summary>Une page sans bloc structuré : elle demande l'IA.</summary>
    public void Plain(string host, string path, string title, string extra = "", string town = "Douala", string date = "Publié il y a 2 jours") =>
        Pages[$"https://{host}{path}"] =
            $"<html><body><h1>{title}</h1><p>Offre d'emploi</p><p>Entreprise : Sawa</p><p>Lieu : {town}</p><p>{date}</p><p>{extra}</p></body></html>";

    /// <summary>Une page avec son bloc <c>JobPosting</c> : elle se lit sans IA.</summary>
    public void Structured(string host, string path, string title, string town = "Douala", string extra = "") =>
        Pages[$"https://{host}{path}"] =
            "<html><head><script type=\"application/ld+json\">{\"@type\":\"JobPosting\",\"title\":\"" + title
            + "\",\"hiringOrganization\":{\"name\":\"Sawa\"},\"jobLocation\":{\"address\":{\"addressLocality\":\"" + town
            + "\"}},\"datePosted\":\"2027-01-08\"}</script></head><body><h1>" + title + "</h1><p>Sawa</p><p>" + town
            + "</p><p>" + extra + "</p></body></html>";

    public static string Number(int number) => number.ToString(CultureInfo.InvariantCulture);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.AbsoluteUri;
        Requests.Enqueue(url);
        if (OnRequest is { } hook)
        {
            await hook(url, cancellationToken);
        }

        if (Answers.TryGetValue(url, out var status))
        {
            return new HttpResponseMessage(status);
        }

        var isRobots = request.RequestUri.AbsolutePath == "/robots.txt";
        if (!Pages.TryGetValue(url, out var page))
        {
            if (!isRobots)
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            page = "";
        }

        var type = isRobots ? "text/plain" : url.EndsWith(".xml", StringComparison.Ordinal) ? "application/rss+xml" : "text/html";
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(page, Encoding.UTF8, type) };
    }
}

/// <summary>Un assistant qui lit la page ligne à ligne et inscrit ses appels, réussis ou non, comme le vrai.</summary>
internal sealed class NightAssistant : IPostingAssistant
{
    private readonly ConcurrentQueue<string> _reads = new();

    public IAiCallLog? Calls { get; set; }

    /// <summary>Le premier mot de chaque page lue : son titre.</summary>
    public IReadOnlyList<string> Reads => [.. _reads];

    public ConcurrentQueue<IReadOnlyList<string>> Classified { get; } = [];

    public Func<string, CancellationToken, Task>? OnRead { get; set; }

    public string? Code { get; set; }

    public async Task<PostingAnswer> Read(string pageText, CancellationToken cancellationToken)
    {
        var lines = pageText.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        _reads.Enqueue(lines[0]);
        var outcome = AiCallOutcomes.ProviderFailed;
        try
        {
            if (OnRead is { } hook)
            {
                await hook(lines[0], cancellationToken);
            }

            outcome = AiCallOutcomes.Succeeded;
            string? Field(string label) => lines.FirstOrDefault(line => line.StartsWith(label, StringComparison.Ordinal))?[label.Length..].Trim();
            return new PostingAnswer(true, false, new PostingDraft(
                lines[0], Field("Entreprise :"), Field("Lieu :"), PostedOn: Field("Publié") is { } posted ? $"Publié {posted}" : null,
                Email: Field("Courriel :"), Phone: Field("Téléphone :")));
        }
        catch (AiOutputRejected)
        {
            outcome = AiCallOutcomes.OutputRejected;
            throw;
        }
        finally
        {
            await Record(AiActions.PostingRead, outcome);
        }
    }

    public async Task<IReadOnlyList<IReadOnlyList<string>>> Classify(
        IReadOnlyList<string> titles, IReadOnlyList<Trade> trades, CancellationToken cancellationToken)
    {
        Classified.Enqueue(titles);
        await Record(AiActions.TradeClassify, AiCallOutcomes.Succeeded);
        return [.. titles.Select(_ => (IReadOnlyList<string>)(Code is null ? [] : [Code, "inventé"]))];
    }

    private Task Record(string action, string outcome) =>
        Calls!.Record(new AiCallResult(action, "scripted", "posting-reader/v1", outcome, 1000, 200));
}