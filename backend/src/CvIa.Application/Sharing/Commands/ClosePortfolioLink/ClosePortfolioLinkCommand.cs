using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Commands.ClosePortfolioLink;

/// <summary>UC-101 : le portfolio supprimé, sa page publique se ferme.</summary>
public sealed record ClosePortfolioLinkCommand(Guid UserId) : ICommand<ClosePortfolioLinkResponse>;