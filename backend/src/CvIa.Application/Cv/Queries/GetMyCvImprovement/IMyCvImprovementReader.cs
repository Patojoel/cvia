namespace CvIa.Application.Cv.Queries.GetMyCvImprovement;

public interface IMyCvImprovementReader
{
    Task<CvImprovementReadModel?> Find(Guid userId, Guid improvementId, CancellationToken cancellationToken);
}