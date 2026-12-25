namespace CvIa.Application.JobSearches.Queries.ListMyJobSearches;

public interface IMyJobSearchesReader
{
    Task<IReadOnlyList<JobSearchSummary>> List(Guid userId, int limit, CancellationToken cancellationToken);
}