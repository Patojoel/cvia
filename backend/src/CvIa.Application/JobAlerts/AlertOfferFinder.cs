using CvIa.Application.Ai;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobAlerts.Commands.GiveAlertOffers;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobAlerts;

/// <summary>
/// UC-121 A2, A3 : une fois par jour, les annonces de la nuit pour toutes les alertes d'un compte, comparées à son CV en un seul appel.
/// Les plus proches sont données. L'assistant en panne : rien aujourd'hui, jamais une proximité inventée.
/// </summary>
public sealed class AlertOfferFinder(
    IJobAlertRepository alerts,
    IJobAlertOfferRepository offers,
    AlertNight night,
    IJobSearchCvReader cvs,
    ICvAssistant assistant,
    AiCallContext callers,
    IQueryDispatcher queries,
    ICommandDispatcher commands,
    TimeProvider clock)
{
    public async Task Run(Guid userId, CancellationToken cancellationToken)
    {
        var mine = await alerts.ListOfOwner(userId, cancellationToken);
        var today = new DateTimeOffset(clock.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);
        // Les offres du jour déjà données : un tour repris après une coupure ne paie pas un second tri.
        if (mine.Count == 0 || await offers.CountSince(userId, today, cancellationToken) >= JobAlertRules.MaxOffersPerDay
            || await cvs.Find(userId, tailoredCvId: null, cancellationToken) is not { } cv)
        {
            return;
        }

        var me = await queries.Send(new GetMeQuery(userId), cancellationToken);
        var found = InTurn(await night.Find(
            userId, mine.Select(alert => (alert.Id, alert.Criteria)), me.CountryCode, cancellationToken));
        if (found.Count == 0)
        {
            return;
        }

        var alertsOf = found.ToDictionary(posting => posting.Id, posting => posting.Alerts);
        var postings = (await night.Read(userId, [.. found.Select(posting => posting.Id)], me.CountryCode, cancellationToken))
            .Select(posting => (Posting: posting, Offer: JobPostings.FromCatalog(
                posting.Sheet, posting.Body, posting.Url, posting.Email, posting.Phone, posting.PostedOn, posting.IsRemote,
                posting.IsResidentsOnly)))
            .ToList();
        if (postings.Count == 0)
        {
            return;
        }

        var briefs = postings.Select(p => p.Offer.ToBrief()).ToList();
        // UC-082 : hors requête et hors tâche IA, le coût de cet appel est quand même imputé au compte.
        using var caller = callers.For(userId);
        var fits = await Compare(cv, briefs, me, cancellationToken);
        var candidates = postings
            .Zip(fits, (posting, fit) => (posting, fit?.Level))
            .Where(pair => pair.Level is not null)
            .Select(pair => (pair.posting, Level: pair.Level!, Alert: alertsOf[pair.posting.Posting.Id]
                .Where(alert => JobAlertRules.IsShown(alert.MinLevel, pair.Level!))
                .Select(alert => (Guid?)alert.Id)
                .FirstOrDefault()))
            .Where(shown => shown.Alert is not null)
            .OrderBy(shown => OfferFitLevels.RankOf(shown.Level))
            .ThenByDescending(shown => shown.posting.Offer.PostedOn ?? DateOnly.MinValue)
            .Select(shown => new AlertCandidate(
                shown.Alert!.Value, shown.posting.Offer, shown.posting.Posting.Fingerprints, shown.posting.Posting.Copies, shown.Level))
            .ToList();
        if (candidates.Count > 0)
        {
            await commands.Send(new GiveAlertOffersCommand(userId, candidates), cancellationToken);
        }
    }

    // Chaque alerte à son tour : une alerte bien fournie ne prend pas toute la place des autres.
    private static List<NightPosting> InTurn(IReadOnlyList<NightPosting> postings) =>
        [.. postings.GroupBy(p => p.Alerts[0].Id)
            .SelectMany(alert => alert.Select((posting, rank) => (posting, rank)))
            .OrderBy(pair => pair.rank)
            .Select(pair => pair.posting)
            .Take(JobAlertRules.MaxRankedPerDay)];

    private async Task<IReadOnlyList<OfferFit?>> Compare(
        CvDocument cv, IReadOnlyList<OfferBrief> briefs, MeReadModel me, CancellationToken cancellationToken)
    {
        try
        {
            return OfferFitRules.Keep(cv, briefs, await assistant.RankOffers(cv, briefs, me.UiLanguage, me.CountryCode, cancellationToken));
        }
        catch (DomainError error) when (error is AiUnavailable or AiOutputRejected)
        {
            return [];
        }
    }
}