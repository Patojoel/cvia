namespace CvIa.Application.JobCatalog.Commands.ReviewJobSourceTerms;

public sealed record ReviewJobSourceTermsResponse(Guid SourceId, bool IsChanged);