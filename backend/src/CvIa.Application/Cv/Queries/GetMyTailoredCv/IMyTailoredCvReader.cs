namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

public interface IMyTailoredCvReader
{
    Task<TailoredCvRow?> Find(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken);
}