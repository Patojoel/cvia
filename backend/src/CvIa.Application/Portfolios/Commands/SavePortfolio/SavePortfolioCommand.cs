using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.SavePortfolio;

/// <summary>UC-101 : choisir le modèle et la présentation de son portfolio ; le crée au besoin.</summary>
public sealed record SavePortfolioCommand(Guid UserId, string Template, string Intro) : ICommand<SavePortfolioResponse>, IRetriedOnConcurrencyConflict;