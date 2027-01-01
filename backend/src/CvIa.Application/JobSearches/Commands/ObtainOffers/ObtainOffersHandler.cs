using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Billing.Commands.SpendCredits;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Commands.RequestJobSearch;
using CvIa.Application.JobSearches.Jobs;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobSearches.Commands.ObtainOffers;

/// <summary>
/// UC-121 R5, R13, R14 : dans un pays prêt, les offres et le débit s'écrivent ensemble. Le prix va avec le nombre donné. Le tri selon le CV
/// est une tâche gratuite, à part (R6).
/// </summary>
public sealed class ObtainOffersHandler(
    IJobSearchRepository searches,
    IAiJobRepository jobs,
    IJobSearchCvReader cvs,
    IOpenPostings postings,
    ITradeNames tradeNames,
    IObtainedPostingRepository obtained,
    ICommandDispatcher commands,
    IIdGenerator ids,
    TimeProvider clock)
    : ICommandHandler<ObtainOffersCommand, ObtainOffersResponse>
{
    public async Task<ObtainOffersResponse> Handle(ObtainOffersCommand command, CancellationToken cancellationToken)
    {
        // Les demandes d'un compte passent une à une : la seconde voit la première, son débit et ses offres.
        await searches.LockAccount(command.UserId, cancellationToken);
        var query = JobSearchRules.Check(command.Query);
        if (await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) is { } done)
        {
            return done.Query == query
                ? new ObtainOffersResponse(done.Id, ObtainOutcome.AlreadyDone)
                : throw new AiJobKeyReused();
        }

        // Sans pays : partout, donc nos seuls pays prêts (R11).
        List<string> countries = command.IsElsewhere
            ? []
            : [.. (await postings.ReadyCountries(cancellationToken)).Where(code => query.CountryCode.Length == 0 || code == query.CountryCode)];
        if (countries.Count == 0)
        {
            if (command.OnlyPostings is not null)
            {
                throw new JobSearchNothingLeft();
            }

            var asked = await commands.Send(
                new RequestJobSearchCommand(command.UserId, command.SearchId, command.IdempotencyKey, query), cancellationToken);
            return new ObtainOffersResponse(asked.SearchId, asked.IsReused ? ObtainOutcome.AlreadyDone : ObtainOutcome.Searching);
        }

        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        query = JobSearchRules.CheckPurchase(query, today);
        if (await cvs.Find(command.UserId, query.TailoredCvId, cancellationToken) is null)
        {
            throw JobSearchCvs.Missing(query.TailoredCvId);
        }

        var allowed = JobSearchRules.OffersAllowed(await searches.Count(command.UserId, now, cancellationToken), query.Offers);
        if (await jobs.FindByKey(command.UserId, command.IdempotencyKey, cancellationToken) is not null)
        {
            throw new AiJobKeyReused();
        }

        // La même porte que le compte gratuit : le nombre annoncé est celui qui est donné.
        var names = await tradeNames.Find(TradeFinder.Keys(query.Job), cancellationToken);
        var criteria = OpenPostingsCriteria.Of(query, countries, names, today) with { Only = command.OnlyPostings };
        var chosen = await postings.List(command.UserId, criteria, allowed, cancellationToken);
        if (chosen.Count == 0)
        {
            throw new JobSearchNothingLeft();
        }

        await commands.Send(
            new SpendCreditsCommand(command.UserId, command.SearchId, JobSearchRules.PriceOf(chosen.Count)), cancellationToken);
        var search = JobSearch.Obtain(command.SearchId, command.UserId, query, now);
        await searches.Add(search, cancellationToken);
        await searches.AddResults(search, [.. chosen.Select(ToResult)], cancellationToken);
        await Keep(command.UserId, chosen, now, cancellationToken);
        await Rank(search, command.IdempotencyKey, now, cancellationToken);
        return new ObtainOffersResponse(search.Id, ObtainOutcome.Given);
    }

    private JobSearchResult ToResult(OpenPosting posting) => new(
        ids.NewId(),
        JobPostings.FromCatalog(
            posting.Sheet, posting.Body, posting.Url, posting.Email, posting.Phone, posting.PostedOn, posting.IsRemote,
            posting.IsResidentsOnly),
        Fit: null);

    // R12 : toutes les empreintes, pour qu'elle ne soit ni recomptée ni repayée par un autre site.
    private async Task Keep(Guid userId, IReadOnlyList<OpenPosting> chosen, DateTimeOffset now, CancellationToken cancellationToken)
    {
        List<ObtainedPosting> mine =
            [.. chosen.SelectMany(posting => posting.Fingerprints).Distinct().Select(print => new ObtainedPosting(userId, print, now))];
        // Une empreinte prise entre la lecture et l'écriture : on ne paie pas cette annonce, la commande repart.
        if (await obtained.AddMissing(mine, cancellationToken) != mine.Count)
        {
            throw new ConcurrencyConflictError();
        }

        await obtained.AddMissing(ObtainedPosting.MarksOf(userId, chosen.Select(posting => posting.Copies), now), cancellationToken);
    }

    private async Task Rank(JobSearch search, string idempotencyKey, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var job = await commands.Send(
            new RequestAiJobCommand(
                search.UserId,
                AiJobKinds.OffersRank,
                Credits: 0,
                idempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(new JobSearchInput(search.Id), JobSearchInput.Json))),
            cancellationToken);
        await searches.AddTask(
            new JobSearchTask(job.JobId, search.UserId, search.Id, JobSearchPurposes.Rank, now), cancellationToken);
    }
}