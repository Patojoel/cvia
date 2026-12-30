using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolio;

/// <summary>UC-101 : effacer son portfolio, ses projets et leurs images. Son site est retiré ; l'adresse reste au compte.</summary>
public sealed record DeletePortfolioCommand(Guid UserId) : ICommand<DeletePortfolioResponse>, IRetriedOnConcurrencyConflict;