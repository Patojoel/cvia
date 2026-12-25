using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.GetMyPortfolio;

public sealed record GetMyPortfolioQuery(Guid UserId) : IQuery<PortfolioReadModel>;