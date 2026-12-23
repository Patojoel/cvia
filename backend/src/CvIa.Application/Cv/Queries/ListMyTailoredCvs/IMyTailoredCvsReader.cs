namespace CvIa.Application.Cv.Queries.ListMyTailoredCvs;

public interface IMyTailoredCvsReader
{
    Task<IReadOnlyList<TailoredCvSummary>> List(Guid userId, CancellationToken cancellationToken);
}