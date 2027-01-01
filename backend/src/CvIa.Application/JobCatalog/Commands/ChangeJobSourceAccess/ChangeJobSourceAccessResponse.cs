namespace CvIa.Application.JobCatalog.Commands.ChangeJobSourceAccess;

public sealed record ChangeJobSourceAccessResponse(Guid SourceId, bool IsChanged);