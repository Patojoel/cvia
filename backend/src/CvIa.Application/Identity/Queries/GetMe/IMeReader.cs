namespace CvIa.Application.Identity.Queries.GetMe;

public interface IMeReader
{
    Task<MeReadModel?> Find(Guid userId, CancellationToken cancellationToken);
}