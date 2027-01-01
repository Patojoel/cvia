using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Queries.GetMyJobSearch;

public sealed class GetMyJobSearchHandler(IMyJobSearchReader reader, JobSearchAvailability availability, TimeProvider clock)
    : IQueryHandler<GetMyJobSearchQuery, JobSearchReadModel>
{
    public async Task<JobSearchReadModel> Handle(GetMyJobSearchQuery query, CancellationToken cancellationToken)
    {
        var search = await reader.Find(query.UserId, query.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        var elsewhere = await availability.Read(cancellationToken);
        // Fermée, ou la recherche trop vieille, on ne propose rien à chercher ailleurs.
        var isProposed = elsewhere.IsOpen && JobSearchRules.CanComplete(search.RequestedAt, search.To, clock.GetUtcNow());
        return search with
        {
            Elsewhere = search.Elsewhere with
            {
                IsOpen = elsewhere.IsOpen,
                ReopensOn = elsewhere.ReopensOn,
                Offers = isProposed ? search.Elsewhere.Offers : 0,
                MaxCredits = isProposed ? search.Elsewhere.MaxCredits : 0,
            },
        };
    }
}