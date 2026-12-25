using CvIa.Application.Shared;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Queries.GetMyJobSearch;

public sealed class GetMyJobSearchHandler(IMyJobSearchReader reader) : IQueryHandler<GetMyJobSearchQuery, JobSearchReadModel>
{
    public async Task<JobSearchReadModel> Handle(GetMyJobSearchQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, query.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
}