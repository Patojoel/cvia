using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCvScore;

public interface IMyGlobalCvScoreReader
{
    Task<CvAssessmentRow<CvQuality>?> Find(Guid userId, Guid globalCvId, CancellationToken cancellationToken);
}