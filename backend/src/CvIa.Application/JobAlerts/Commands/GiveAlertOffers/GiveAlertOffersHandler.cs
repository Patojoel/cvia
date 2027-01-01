using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobAlerts.Commands.GiveAlertOffers;

/// <summary>
/// UC-121 A3 et R12 : 3 offres par compte et par jour au plus. Chacune est notée comme obtenue dans la même transaction. Une alerte
/// supprimée pendant le tri ne reçoit rien.
/// </summary>
public sealed class GiveAlertOffersHandler(
    IJobAlertRepository alerts,
    IJobAlertOfferRepository offers,
    IJobSearchRepository searches,
    IObtainedPostingRepository obtained,
    IIdGenerator ids,
    TimeProvider clock)
    : ICommandHandler<GiveAlertOffersCommand, GiveAlertOffersResponse>
{
    public async Task<GiveAlertOffersResponse> Handle(GiveAlertOffersCommand command, CancellationToken cancellationToken)
    {
        // Le verrou du compte : un achat ou un second tour en même temps passe avant ou après, jamais au milieu.
        await searches.LockAccount(command.UserId, cancellationToken);
        var now = clock.GetUtcNow();
        var today = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var left = JobAlertRules.MaxOffersPerDay - await offers.CountSince(command.UserId, today, cancellationToken);
        var open = (await alerts.ListOfOwner(command.UserId, cancellationToken)).Select(alert => alert.Id).ToHashSet();
        var mine = await obtained.Find(
            command.UserId, [.. command.Candidates.SelectMany(c => c.KnownBy).Distinct()], cancellationToken);
        var chosen = command.Candidates
            .Where(c => open.Contains(c.AlertId) && !c.KnownBy.Any(mine.Contains))
            .Take(Math.Max(left, 0))
            .ToList();
        if (chosen.Count == 0)
        {
            return new GiveAlertOffersResponse(0);
        }

        await offers.Add(
            [.. chosen.Select(c => new JobAlertOffer(ids.NewId(), command.UserId, c.AlertId, c.Posting, c.Level, now))], cancellationToken);
        List<ObtainedPosting> kept =
            [.. chosen.SelectMany(c => c.Fingerprints).Distinct().Select(print => new ObtainedPosting(command.UserId, print, now))];
        if (await obtained.AddMissing(kept, cancellationToken) != kept.Count)
        {
            throw new ConcurrencyConflictError();
        }

        await obtained.AddMissing(ObtainedPosting.MarksOf(command.UserId, chosen.Select(c => c.Copies), now), cancellationToken);

        return new GiveAlertOffersResponse(chosen.Count);
    }
}