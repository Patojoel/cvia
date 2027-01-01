using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.CountJobSearch;

/// <summary>UC-121 R1 à R4 : aucun crédit, aucun appel à l'extérieur. Un compte à zéro est la seule chose écrite.</summary>
public sealed class CountJobSearchHandler(
    IOpenPostings postings,
    ITradeNames tradeNames,
    IEmptySearchRepository emptySearches,
    IJobSearchRepository searches,
    JobSearchAvailability availability,
    IIdGenerator ids,
    NightSchedule schedule,
    TimeProvider clock)
    : ICommandHandler<CountJobSearchCommand, JobSearchCountReadModel>
{
    public async Task<JobSearchCountReadModel> Handle(CountJobSearchCommand command, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var query = JobSearchRules.CheckScope(JobSearchRules.Check(command.Query), today);
        var elsewhere = await availability.Read(cancellationToken);
        var ready = await postings.ReadyCountries(cancellationToken);
        // Sans pays : partout, donc nos seuls pays prêts (R11).
        List<string> countries = [.. ready.Where(code => query.CountryCode.Length == 0 || code == query.CountryCode)];
        if (countries.Count == 0)
        {
            return new JobSearchCountReadModel(
                false, 0, 0, JobSearchRules.Prices, new CountElsewhere(elsewhere.IsOpen, elsewhere.ReopensOn, 0, 0), 0, 0, null);
        }

        var names = await tradeNames.Find(TradeFinder.Keys(query.Job), cancellationToken);
        var criteria = OpenPostingsCriteria.Of(query, countries, names, today);
        var totals = await postings.Count(command.UserId, criteria, cancellationToken);
        var missing = elsewhere.IsOpen ? JobSearchRules.ElsewhereFor(totals.Offers) : new JobSearchPrice(0, 0);
        var (wholeCountry, longerPeriod) = (0, 0);
        Guid? previous = null;
        if (totals.Offers == 0)
        {
            // R13 : zéro parce qu'il les a déjà : l'ancienne liste se rouvre.
            previous = await searches.FindLatestWithOffers(command.UserId, query.ReadyHash(), cancellationToken);
            if (query.Town.Length > 0)
            {
                wholeCountry = await CountWith(OpenPostingsCriteria.Of(query with { Town = "" }, countries, names, today));
            }

            var longest = today.AddDays(-JobSearchRules.MaxPeriodDays);
            if (criteria.From > longest)
            {
                longerPeriod = await CountWith(criteria with { From = longest, To = today.AddDays(1) });
            }

            if (EmptySearch.Of(query.CountryCode, query.Job, query.Town) is { } empty)
            {
                // UC-122 : au jour du fuseau du service, celui dont le suivi fait ses mois.
                await emptySearches.Record(
                    ids.NewId(), command.UserId, empty, schedule.NightOf(clock.GetUtcNow()), cancellationToken);
            }
        }

        return new JobSearchCountReadModel(
            true,
            totals.Offers,
            totals.ResidentsOnly,
            JobSearchRules.PricesFor(totals.Offers),
            new CountElsewhere(elsewhere.IsOpen, elsewhere.ReopensOn, missing.Offers, missing.Credits),
            wholeCountry,
            longerPeriod,
            previous);

        async Task<int> CountWith(OpenPostingsCriteria wider) =>
            (await postings.Count(command.UserId, wider, cancellationToken)).Offers;
    }
}