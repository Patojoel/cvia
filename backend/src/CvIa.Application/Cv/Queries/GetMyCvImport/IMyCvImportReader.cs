namespace CvIa.Application.Cv.Queries.GetMyCvImport;

public interface IMyCvImportReader
{
    Task<CvImportReadModel?> Find(Guid userId, Guid importId, CancellationToken cancellationToken);
}