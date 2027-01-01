namespace CvIa.Application.JobCatalog.Commands.StopJobSource;

public sealed record StopJobSourceResponse(Guid SourceId, bool IsStopped);