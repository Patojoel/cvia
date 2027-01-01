using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoNight;

/// <summary>
/// 130 annonces inventées, dont des sans date et des réservées aux résidents, plus des doubles, et une source en échec. Relancée,
/// elle n'ajoute rien à une source déjà lue.
/// </summary>
public sealed class SeedDemoNightHandler(
    IJobSourceRepository sources,
    ISourceReadingRepository readings,
    ICatalogPostingRepository postings,
    ITradeNames tradeNames,
    INightWork work,
    IIdGenerator ids,
    TimeProvider clock)
    : ICommandHandler<SeedDemoNightCommand, SeedDemoNightResponse>
{
    private const int PerSource = 65;
    private const int Duplicates = 3;

    private static readonly (string Country, string Host, string[] Towns)[] Sites =
    [
        ("CM", "mboa-carrieres", ["Douala", "Yaoundé", "Bafoussam", "Garoua", "Kribi"]),
        ("CA", "rive-sud-emplois", ["Montréal", "Québec", "Longueuil", "Gatineau", "Sherbrooke"]),
    ];

    public async Task<SeedDemoNightResponse> Handle(SeedDemoNightCommand command, CancellationToken cancellationToken)
    {
        var at = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(at.UtcDateTime);
        var added = 0;
        foreach (var (country, host, towns) in Sites)
        {
            var key = SiteAddress.TryParse($"https://{host}.exemple.test")!.Key;
            if (await sources.FindId(country, key, cancellationToken) is not { } sourceId
                || await work.FirstSeenOn(sourceId, cancellationToken) is not null)
            {
                continue;
            }

            added += await ReadOneNight(sourceId, country, host, towns, today, at, cancellationToken);
        }

        // Une lecture en échec, pour le rapport du matin, à la première démonstration seulement.
        var silent = SiteAddress.TryParse("https://sawa-emploi.exemple.test")!.Key;
        if (added > 0 && await sources.FindId("CM", silent, cancellationToken) is { } failing)
        {
            var reading = await readings.Open(ids.NewId(), failing, today, at, cancellationToken);
            await readings.Complete(reading.Id, ReadingOutcomes.Failed, "unreachable", at, cancellationToken);
        }

        return new SeedDemoNightResponse(added);
    }

    private async Task<int> ReadOneNight(
        Guid sourceId, string country, string host, string[] towns, DateOnly night, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var reading = await readings.Open(ids.NewId(), sourceId, night, at, cancellationToken);
        List<ListedPage> pages =
        [
            .. Enumerable.Range(1, PerSource + Duplicates).Select(n => new ListedPage(
                ids.NewId(), FormattableString.Invariant($"https://{host}.exemple.test/annonces/{n}"), "demo", night)),
        ];
        await readings.SaveList(sourceId, night, pages, cancellationToken);

        var written = new List<Guid>(PerSource);
        for (var n = 0; n < PerSource; n++)
        {
            var posting = DemoPostings.At(n, country, host, towns[n % towns.Length], night);
            var names = await tradeNames.Find(TradeFinder.Keys(posting.Sheet.Title), cancellationToken);
            var id = ids.NewId();
            await postings.Add(id, posting, posting.SearchWords(TradeFinder.Find(posting.Sheet.Title, names)), night, cancellationToken);
            written.Add(id);
            await Save(pages[n], night, id, reason: null, cancellationToken);
        }

        // La même annonce sous une deuxième adresse : une seule dans la base.
        for (var n = 0; n < Duplicates; n++)
        {
            await Save(pages[PerSource + n], night, written[n], PageOutcomes.Copy, cancellationToken);
        }

        await readings.SetCount(reading.Id, ReadingCounts.Listed, pages.Count, cancellationToken);
        await readings.SetCount(reading.Id, ReadingCounts.Added, PerSource, cancellationToken);
        await readings.SetCount(reading.Id, ReadingCounts.Duplicate, Duplicates, cancellationToken);
        await readings.Complete(reading.Id, ReadingOutcomes.Done, null, at, cancellationToken);
        return PerSource;
    }

    private Task Save(ListedPage page, DateOnly night, Guid postingId, string? reason, CancellationToken cancellationToken) =>
        readings.Save(new PageReading(page.Id, night, page.ListHash, null, PageOutcomes.Kept, reason, postingId), cancellationToken);
}