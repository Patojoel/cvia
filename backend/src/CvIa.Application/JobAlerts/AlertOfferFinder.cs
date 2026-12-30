using CvIa.Application.Ai;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobAlerts.Commands.KeepAlertSearch;
using CvIa.Application.JobAlerts.Commands.SaveAlertOffers;
using CvIa.Application.JobAlerts.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobAlerts;

/// <summary>
/// UC-103 : une fois par jour, les nouvelles annonces des alertes d'un compte, comparées à son CV en un seul appel. L'assistant ou le
/// fournisseur en panne : rien de nouveau aujourd'hui, jamais une proximité inventée.
/// </summary>
public sealed class AlertOfferFinder(
    IJobAlertRepository alerts,
    IJobAlertOfferRepository offers,
    IAlertSearches searches,
    IReadOffersReader readOffers,
    IJobSearchProvider provider,
    IJobSearchCvReader cvs,
    ICvAssistant assistant,
    AiCallContext callers,
    IQueryDispatcher queries,
    ICommandDispatcher commands,
    IIdGenerator ids,
    TimeProvider clock)
{
    public async Task Run(Guid userId, CancellationToken cancellationToken)
    {
        // R2 : la limite tient aussi quand deux créations se sont croisées.
        var mine = (await alerts.ListOfOwner(userId, cancellationToken)).Take(JobAlertRules.MaxAlerts).ToList();
        if (mine.Count == 0 || await cvs.Find(userId, tailoredCvId: null, cancellationToken) is not { } cv)
        {
            return;
        }

        var me = await queries.Send(new GetMeQuery(userId), cancellationToken);
        var candidates = await NewPostings(userId, mine, me, cancellationToken);
        if (candidates.Count == 0)
        {
            return;
        }

        var briefs = candidates.Select(c => c.Posting.ToBrief()).ToList();
        // UC-082 : hors requête et hors tâche IA, le coût de cet appel est quand même imputé au compte.
        using var caller = callers.For(userId);
        var fits = await Compare(cv, briefs, me, cancellationToken);
        var now = clock.GetUtcNow();
        var compared = candidates
            .Select((candidate, index) => (candidate.AlertId, candidate.Posting, Level: index < fits.Count ? fits[index]?.Level : null))
            .Where(offer => offer.Level is not null)
            .Select(offer => new JobAlertOffer(ids.NewId(), userId, offer.AlertId, offer.Posting, offer.Level!, now))
            .ToList();
        if (compared.Count > 0)
        {
            await commands.Send(new SaveAlertOffersCommand(userId, compared), cancellationToken);
        }
    }

    /// <summary>R4, R5 : ce que le compte n'a jamais vu, une fois même si deux alertes le trouvent, les plus récentes d'abord.</summary>
    private async Task<List<(Guid AlertId, JobPosting Posting)>> NewPostings(
        Guid userId, IReadOnlyList<JobAlert> mine, MeReadModel me, CancellationToken cancellationToken)
    {
        var seen = (await offers.KnownUrls(userId, cancellationToken)).ToHashSet(StringComparer.Ordinal);
        var shared = await readOffers.Latest(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), cancellationToken);
        var found = new List<(Guid AlertId, JobPosting Posting)>();
        // R3 : une seule recherche payée par compte et par jour ; ses autres alertes ont leur tour les jours suivants.
        var canPay = true;
        foreach (var alert in mine)
        {
            var (searched, isPaid) = await Search(alert.Criteria, me, canPay, cancellationToken);
            canPay &= !isPaid;
            var candidates = searched.Select(posting => new AlertPosting(posting, ""))
                .Concat(shared.Where(offer => JobAlertRules.IsAbout(alert.Criteria, offer.Posting)))
                .Where(candidate => JobAlertRules.FitsContract(alert.Criteria, candidate));
            foreach (var candidate in candidates)
            {
                if (seen.Add(JobAlertRules.UrlHash(candidate.Posting)))
                {
                    found.Add((alert.Id, candidate.Posting));
                }
            }
        }

        return found.OrderByDescending(offer => offer.Posting.PostedOn ?? DateOnly.MinValue).Take(JobAlertRules.MaxOffersPerDay).ToList();
    }

    /// <summary>
    /// R3 : la recherche de moins de 3 jours d'un autre compte sert aussi ; au-delà du budget du jour, la dernière connue. Une recherche en
    /// échec compte comme les autres, car le fournisseur a pu la facturer : elle se note donc avant de partir.
    /// </summary>
    private async Task<(IReadOnlyList<JobPosting> Postings, bool IsPaid)> Search(
        JobAlertCriteria criteria, MeReadModel me, bool canPay, CancellationToken cancellationToken)
    {
        var query = new JobSearchQuery(criteria.Job, criteria.Town, me.CountryCode, me.UiLanguage, TailoredCvId: null);
        var now = clock.GetUtcNow();
        var known = await searches.Find(query.Hash(), cancellationToken);
        if (!canPay
            || (known is not null && now - known.SearchedAt < JobAlertRules.ReuseSearchFor)
            || provider.MonthlySearches == 0
            || await searches.CountSince(now - JobSearchRules.Day, cancellationToken) >= searches.SearchesPerDay)
        {
            return (known?.Postings ?? [], false);
        }

        var before = known?.Postings ?? [];
        await commands.Send(new KeepAlertSearchCommand(new AlertSearch(query.Hash(), before, now)), cancellationToken);
        if (await Find(query, now, cancellationToken) is not { } postings)
        {
            return (before, true);
        }

        await commands.Send(new KeepAlertSearchCommand(new AlertSearch(query.Hash(), postings, now)), cancellationToken);
        return (postings, true);
    }

    private async Task<IReadOnlyList<JobPosting>?> Find(JobSearchQuery query, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            return JobPostings.Keep(await provider.Find(query, cancellationToken), query, DateOnly.FromDateTime(now.UtcDateTime));
        }
        catch (JobSearchUnavailable)
        {
            return null;
        }
    }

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