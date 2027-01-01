using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceTrials;

/// <summary>
/// Un essai réussi sur une source active, un sur une source arrêtée, et un qui ne lit rien. Relancée, elle ne change rien à une source
/// déjà essayée.
/// </summary>
public sealed class SeedDemoJobSourceTrialsHandler(
    IJobSourceRepository sources,
    IJobSourceTrialRepository trials,
    IAiJobRepository jobs,
    IDemoAdmin admins,
    IIdGenerator ids,
    TimeProvider clock)
    : ICommandHandler<SeedDemoJobSourceTrialsCommand, SeedDemoJobSourceTrialsResponse>
{
    private static readonly (string Country, string Host, int Read, string Then)[] Trials =
    [
        ("CM", "sawa-emploi", 2, SourceSteps.Active),
        ("CM", "mboa-carrieres", 1, SourceSteps.Stopped),
        ("CA", "rive-sud-emplois", 0, SourceSteps.ToCheck),
    ];

    public async Task<SeedDemoJobSourceTrialsResponse> Handle(
        SeedDemoJobSourceTrialsCommand command, CancellationToken cancellationToken)
    {
        if (await admins.Find(cancellationToken) is not { } adminId)
        {
            return new SeedDemoJobSourceTrialsResponse(0, HasAdmin: false);
        }

        var added = 0;
        var at = clock.GetUtcNow();
        foreach (var (country, host, read, then) in Trials)
        {
            var key = SiteAddress.TryParse($"https://{host}.exemple.test")!.Key;
            if (await sources.FindId(country, key, cancellationToken) is not { } id)
            {
                continue;
            }

            var source = await sources.Get(id, cancellationToken);
            var idempotencyKey = $"demo-trial-{id:N}";
            if (source.Access.ListUrl is not { } listUrl || await jobs.FindByKey(adminId, idempotencyKey, cancellationToken) is not null)
            {
                continue;
            }

            // Les sources restées sans contrôle le reçoivent ici.
            if (source.Robots is null)
            {
                source.RecordRobots(listUrl, new RobotsCheck(RobotsVerdicts.Allowed, null), ids.NewId(), null, at);
            }

            if (source.Terms is null)
            {
                source.ReviewTerms(
                    TermsVerdicts.Silent, "Exemple inventé.", "Lecteur de démonstration", DateOnly.FromDateTime(at.UtcDateTime),
                    ids.NewId(), null, at);
            }

            var job = AiJob.Request(ids.NewId(), adminId, AiJobKinds.SourceTrial, null, idempotencyKey, at);
            job.Succeed(at);
            await jobs.Save(job, input: null, cancellationToken);
            await trials.Add(new JobSourceTrial(job.Id, id, source.Access.Revision, at, Report(listUrl, read)), cancellationToken);
            if (then != SourceSteps.ToCheck)
            {
                source.Activate(hasSuccessfulTrial: true, ids.NewId(), null, at);
            }

            if (then == SourceSteps.Stopped)
            {
                // Une étape datée après l'activation, pour que la dernière soit l'arrêt.
                source.Stop("Arrêt de démonstration.", ids.NewId(), null, at.AddSeconds(1));
            }

            await sources.Save(source, cancellationToken);
            added++;
        }

        return new SeedDemoJobSourceTrialsResponse(added, HasAdmin: true);
    }

    private static TrialReport Report(string listUrl, int read)
    {
        var postings = Enumerable.Range(1, read)
            .Select(number => new CatalogReading(
                $"{listUrl}/{number}", number == 1 ? "Comptable" : "Vendeuse", "Exemple SARL", "Douala", "cdi", "",
                new DateOnly(2026, 12, 28), null, IsRemote: false, IsResidentsOnly: false, ["Tenir la caisse"], ["Excel"],
                HasContact: true, ReadByAi: true))
            .ToList();
        return new TrialReport(read == 0 ? 0 : 3, Failure: null, SuggestedLinkFilter: null, postings, []);
    }
}