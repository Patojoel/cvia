namespace CvIa.Application.JobCatalog.Commands.ActivateJobSource;

public sealed record ActivateJobSourceResponse(Guid SourceId, bool IsActivated);