using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Commands.UnpublishSite;

/// <summary>
/// UC-110 R4 : retirer son site du web. <paramref name="PublishedBy"/> : seulement s'il était en ligne à cet instant (R7, le CV global
/// supprimé) ; sans lui, toujours.
/// </summary>
public sealed record UnpublishSiteCommand(Guid UserId, DateTimeOffset? PublishedBy = null) : ICommand<UnpublishSiteResponse>, IRetriedOnConcurrencyConflict;