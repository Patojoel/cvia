using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolio;

/// <summary>UC-101 : effacer son portfolio, ses projets et leurs images. Sa page publique répond alors 404.</summary>
public sealed record DeletePortfolioCommand(Guid UserId) : ICommand<DeletePortfolioResponse>, IRetriedOnConcurrencyConflict;