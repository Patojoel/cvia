using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCv;

public sealed record MyGlobalCvRow(Guid Id, CvDocument Document, int Version, DateTimeOffset UpdatedAt);

public interface IMyGlobalCvReader
{
    Task<MyGlobalCvRow?> Find(Guid userId, CancellationToken cancellationToken);
}