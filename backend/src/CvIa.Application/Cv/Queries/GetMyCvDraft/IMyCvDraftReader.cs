namespace CvIa.Application.Cv.Queries.GetMyCvDraft;

public interface IMyCvDraftReader
{
    Task<CvDraftReadModel?> Find(Guid userId, CancellationToken cancellationToken);
}