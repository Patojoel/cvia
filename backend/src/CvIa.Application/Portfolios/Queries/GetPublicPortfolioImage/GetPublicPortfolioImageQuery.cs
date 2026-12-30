using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolioImage;

/// <summary>UC-110 : une image d'un projet de ce site.</summary>
public sealed record GetPublicPortfolioImageQuery(string Address, Guid ImageId) : IQuery<PublicPortfolioImage>;

public sealed record PublicPortfolioImage(byte[] Content, bool IsListed);