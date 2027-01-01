using CvIa.Application.Cv.Queries.GetMyCvChoices;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Queries.GetJobSearchOptions;

/// <summary>Les métiers viennent du CV, les villes du CV puis des choix préparés pour le pays (UC-039). Un CV absent n'est pas une erreur : R2 le dit.</summary>
public sealed class GetJobSearchOptionsHandler(
    IJobSearchCvReader cvs,
    JobSearchAvailability availability,
    IOpenPostings postings,
    IJobSearchRepository searches,
    IQueryDispatcher queries,
    TimeProvider clock)
    : IQueryHandler<GetJobSearchOptionsQuery, JobSearchOptionsReadModel>
{
    public async Task<JobSearchOptionsReadModel> Handle(GetJobSearchOptionsQuery query, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        var choices = await queries.Send(new GetMyCvChoicesQuery(query.UserId, query.Language), cancellationToken);
        var cv = await cvs.Find(query.UserId, query.TailoredCvId, cancellationToken);
        if (cv is null && query.TailoredCvId is not null)
        {
            throw new TailoredCvNotFound();
        }

        var elsewhere = await availability.Read(cancellationToken);
        var done = await searches.Count(query.UserId, clock.GetUtcNow(), cancellationToken);
        return new JobSearchOptionsReadModel(
            cv is not null,
            me.CountryCode,
            cv is null ? [] : JobSearchSuggestions.Jobs(cv),
            JobSearchSuggestions.Towns(cv, choices.Cities),
            JobSearchRules.Prices,
            await postings.ReadyCountries(cancellationToken),
            Math.Max(0, JobSearchRules.DailyLimit - done.InDay),
            Math.Max(0, JobSearchRules.MonthlyOffers - done.OffersInMonth),
            new ElsewhereStatus(elsewhere.IsOpen, elsewhere.ReopensOn));
    }
}