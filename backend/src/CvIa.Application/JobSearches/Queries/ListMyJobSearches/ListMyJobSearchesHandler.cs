using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Queries.ListMyJobSearches;

public sealed class ListMyJobSearchesHandler(IMyJobSearchesReader reader) : IQueryHandler<ListMyJobSearchesQuery, IReadOnlyList<JobSearchSummary>>
{
    private const int Limit = 100;

    public Task<IReadOnlyList<JobSearchSummary>> Handle(ListMyJobSearchesQuery query, CancellationToken cancellationToken) =>
        reader.List(query.UserId, Limit, cancellationToken);
}