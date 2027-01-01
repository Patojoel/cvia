namespace CvIa.Application.JobCatalog.Queries.GetJobSource;

/// <summary>La source telle que la base la garde, ce que disent les essais de sa révision.</summary>
public sealed record JobSourceRow(JobSourceDetailReadModel Source, bool HasSuccessfulTrial, bool IsSiteBlocked);

public interface IGetJobSourceReader
{
    /// <summary>Ce que la base garde ; <c>Missing</c> et <c>Refusals</c> sont laissés vides.</summary>
    Task<JobSourceRow?> Read(Guid sourceId, CancellationToken cancellationToken);
}