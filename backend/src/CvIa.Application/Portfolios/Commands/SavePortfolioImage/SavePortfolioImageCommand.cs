using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Commands.SavePortfolioImage;

/// <summary>UC-101 : enregistrer une image déjà refaite. Rejouée en cas de conflit, sans refaire l'image.</summary>
public sealed record SavePortfolioImageCommand(Guid UserId, Guid ProjectId, Guid ImageId, PortfolioPicture Picture) : ICommand<SavePortfolioImageResponse>, IRetriedOnConcurrencyConflict;