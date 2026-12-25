namespace CvIa.Application.JobSearches.Queries.GetMyJobSearch;

public interface IMyJobSearchReader
{
    Task<JobSearchReadModel?> Find(Guid userId, Guid searchId, CancellationToken cancellationToken);
}