using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceChecks;

/// <summary>Une source par état utile. Relancée, elle ne change rien à ce qui est déjà posé.</summary>
public sealed class SeedDemoJobSourceChecksHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<SeedDemoJobSourceChecksCommand, SeedDemoJobSourceChecksResponse>
{
    private static readonly (string Country, string Host, string? Robots, int? Delay, string? Terms, string? Discarded)[] Checks =
    [
        ("CM", "sawa-emploi", RobotsVerdicts.Allowed, null, TermsVerdicts.Silent, null),
        ("CM", "mboa-carrieres", RobotsVerdicts.Allowed, 10, TermsVerdicts.Allowed, null),
        ("CM", "bafoussam-metiers", RobotsVerdicts.Forbidden, null, null, null),
        ("CM", "garoua-recrute", RobotsVerdicts.Allowed, null, TermsVerdicts.LinkRequired, null),
        ("CA", "boreal-carrieres", null, null, null, "Le site refuse par écrit la reprise de ses annonces (démo)."),
    ];

    public async Task<SeedDemoJobSourceChecksResponse> Handle(
        SeedDemoJobSourceChecksCommand command, CancellationToken cancellationToken)
    {
        var checkedSources = 0;
        var at = clock.GetUtcNow();
        foreach (var (country, host, robots, delay, terms, discarded) in Checks)
        {
            var key = SiteAddress.TryParse($"https://{host}.exemple.test")!.Key;
            if (await sources.FindId(country, key, cancellationToken) is not { } id)
            {
                continue;
            }

            var source = await sources.Get(id, cancellationToken);
            if (robots is not null && source.Access.ListUrl is { } listUrl)
            {
                source.RecordRobots(listUrl, new RobotsCheck(robots, delay), ids.NewId(), actorId: null, at);
            }

            if (terms is not null && source.Terms is null)
            {
                source.ReviewTerms(terms, "Exemple inventé.", "Lecteur de démonstration", DateOnly.FromDateTime(at.UtcDateTime), ids.NewId(), null, at);
            }

            if (discarded is not null)
            {
                source.Discard(discarded, ids.NewId(), actorId: null, at);
            }

            await sources.Save(source, cancellationToken);
            checkedSources++;
        }

        return new SeedDemoJobSourceChecksResponse(checkedSources);
    }
}