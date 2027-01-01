namespace CvIa.Application.JobCatalog.Commands.DiscardJobSource;

public sealed record DiscardJobSourceResponse(Guid SourceId, bool IsChanged);