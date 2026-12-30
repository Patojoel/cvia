using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolio;

/// <summary>UC-110 : le site à cette adresse, lu sans compte.</summary>
public sealed record GetPublicPortfolioQuery(string Address) : IQuery<PublicPortfolioReadModel>;