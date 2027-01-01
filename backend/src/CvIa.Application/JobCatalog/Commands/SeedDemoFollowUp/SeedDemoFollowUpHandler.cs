using CvIa.Application.Ai.Commands.RecordAiCall;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SeedDemoFollowUp;

/// <summary>
/// Le Cameroun est mis prêt avec des seuils de démonstration : il reste sous les vrais seuils, ce que le suivi signale. Le Canada ne
/// l'est pas. Relancée, elle ne change rien.
/// </summary>
public sealed class SeedDemoFollowUpHandler(
    IPreparedCountryRepository countries,
    ICatalogUpkeep upkeep,
    ICommandDispatcher commands,
    IIdGenerator ids,
    TimeProvider clock)
    : ICommandHandler<SeedDemoFollowUpCommand, SeedDemoFollowUpResponse>
{
    private static readonly (string Action, string Model, bool IsInTask)[] Calls =
    [
        (AiActions.PostingRead, "scripted", true),
        (AiActions.PostingRead, "scripted", true),
        // Un modèle sans tarif : « 1 appel sans coût connu ».
        (AiActions.PostingRead, "demo-sans-tarif", true),
        (AiActions.TradeClassify, "scripted", true),
        (AiActions.RankOffers, "scripted", true),
        (AiActions.RankOffers, "scripted", false),
    ];

    public async Task<SeedDemoFollowUpResponse> Handle(SeedDemoFollowUpCommand command, CancellationToken cancellationToken)
    {
        var at = clock.GetUtcNow();
        if (await countries.Find("CM", cancellationToken) is not { } country)
        {
            return new SeedDemoFollowUpResponse(false);
        }

        var (sources, postings) = await upkeep.Figures("CM", DateOnly.FromDateTime(at.UtcDateTime), null, cancellationToken);
        if (!country.Assess(sources, postings, minSources: 1, minPostings: 1, at))
        {
            return new SeedDemoFollowUpResponse(false);
        }

        await countries.Save(country, cancellationToken);
        foreach (var (action, model, isInTask) in Calls)
        {
            await commands.Send(
                new RecordAiCallCommand(
                    null, isInTask ? ids.NewId() : null, new AiCallResult(action, model, "demo", AiCallOutcomes.Succeeded, 2_000, 300), "CM"),
                cancellationToken);
        }

        return new SeedDemoFollowUpResponse(true);
    }
}