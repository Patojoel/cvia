using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.DeletePortfolioProject;

/// <summary>UC-101 : retirer un projet et ses images.</summary>
public sealed record DeletePortfolioProjectCommand(Guid UserId, Guid ProjectId) : ICommand<DeletePortfolioProjectResponse>, IRetriedOnConcurrencyConflict;