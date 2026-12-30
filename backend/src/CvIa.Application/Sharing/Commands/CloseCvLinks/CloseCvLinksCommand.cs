using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Commands.CloseCvLinks;

/// <summary>UC-037 : le CV global supprimé, sa page publique se ferme.</summary>
public sealed record CloseCvLinksCommand(Guid UserId) : ICommand<CloseCvLinksResponse>;