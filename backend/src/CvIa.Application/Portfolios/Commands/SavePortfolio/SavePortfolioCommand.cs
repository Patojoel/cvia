using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.SavePortfolio;

/// <summary>UC-109 : choisir l'allure et la présentation de son portfolio ; le crée au besoin.</summary>
public sealed record SavePortfolioCommand(Guid UserId, PortfolioAppearance Appearance) : ICommand<SavePortfolioResponse>, IRetriedOnConcurrencyConflict;