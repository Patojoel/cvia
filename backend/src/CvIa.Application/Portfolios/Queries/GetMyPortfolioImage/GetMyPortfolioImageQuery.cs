using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;

public sealed record GetMyPortfolioImageQuery(Guid UserId, Guid ImageId) : IQuery<PortfolioImageReadModel>;

/// <summary>Une image WebP d'un projet du compte.</summary>
public sealed record PortfolioImageReadModel(byte[] Content);

public interface IMyPortfolioImageReader
{
    Task<PortfolioImageReadModel?> Find(Guid userId, Guid imageId, CancellationToken cancellationToken);
}