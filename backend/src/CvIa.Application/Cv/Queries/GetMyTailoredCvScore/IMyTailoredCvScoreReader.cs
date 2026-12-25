using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCvScore;

public interface IMyTailoredCvScoreReader
{
    Task<CvAssessmentRow<TailoredCvScore>?> Find(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken);
}