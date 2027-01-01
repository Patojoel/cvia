namespace CvIa.Application.JobCatalog.Commands.ReopenJobSource;

public sealed record ReopenJobSourceResponse(Guid SourceId, bool IsChanged);