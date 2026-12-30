using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.SavePortfolioProject;

/// <summary>UC-101, UC-109 : ajouter un projet ou le modifier ; ses images ne changent pas. L'id vient du front.</summary>
public sealed record SavePortfolioProjectCommand(
    Guid UserId, Guid ProjectId, string Title, string Role, string Year, string Place, string Description, IReadOnlyList<string> Links)
    : ICommand<SavePortfolioProjectResponse>, IRetriedOnConcurrencyConflict;