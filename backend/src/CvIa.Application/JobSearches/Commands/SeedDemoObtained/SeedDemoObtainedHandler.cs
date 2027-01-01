using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobSearches.Commands.SeedDemoObtained;

public sealed class SeedDemoObtainedHandler(
    IOpenPostings postings,
    IObtainedPostingRepository obtained,
    IEmptySearchRepository emptySearches,
    ICommandDispatcher commands,
    IIdGenerator ids,
    NightSchedule schedule,
    TimeProvider clock)
    : ICommandHandler<SeedDemoObtainedCommand, SeedDemoObtainedResponse>
{
    private const int Offers = 3;

    public async Task<SeedDemoObtainedResponse> Handle(SeedDemoObtainedCommand command, CancellationToken cancellationToken)
    {
        var at = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(at.UtcDateTime);
        foreach (var (job, town) in new[] { ("couturier", "Kribi"), ("soudeur", "Limbé") })
        {
            await emptySearches.Record(ids.NewId(), command.UserId, EmptySearch.Of("CM", job, town)!, schedule.NightOf(at), cancellationToken);
        }

        // Relancée, elle n'en prend pas trois de plus.
        if (await obtained.HasAny(command.UserId, cancellationToken))
        {
            return new SeedDemoObtainedResponse(0);
        }

        var query = new JobSearchQuery("comptable", "", "CM", "fr", null) { Offers = Offers };
        // Une vraie recherche payée quand le compte le peut ; jamais dans un pays pas prêt, qui appellerait le fournisseur.
        if ((await postings.ReadyCountries(cancellationToken)).Contains("CM"))
        {
            try
            {
                await commands.Send(
                    new ObtainOffersCommand(command.UserId, ids.NewId(), "demo-job-search", query, IsElsewhere: false),
                    cancellationToken);
                return new SeedDemoObtainedResponse(Offers);
            }
            catch (DomainError error) when (error is BusinessRuleViolation or NotFoundError or ConflictError)
            {
                // Sans CV, sans crédits ou sans annonce de plus : quelques annonces seulement notées comme obtenues.
            }
        }

        var chosen = await postings.List(
            command.UserId, OpenPostingsCriteria.Of(query, ["CM"], new Dictionary<string, KnownTradeName>(), today), Offers, cancellationToken);
        await obtained.AddMissing(ObtainedPosting.MarksOf(command.UserId, chosen.Select(posting => posting.Copies), at), cancellationToken);
        return new SeedDemoObtainedResponse(await obtained.AddMissing(
            [.. chosen.SelectMany(posting => posting.Fingerprints).Select(print => new ObtainedPosting(command.UserId, print, at))],
            cancellationToken));
    }
}