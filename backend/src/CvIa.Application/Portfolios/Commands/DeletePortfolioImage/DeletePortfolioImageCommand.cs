using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolioImage;

/// <summary>UC-101 : retirer une image d'un projet.</summary>
public sealed record DeletePortfolioImageCommand(Guid UserId, Guid ProjectId, Guid ImageId) : ICommand<DeletePortfolioImageResponse>, IRetriedOnConcurrencyConflict;