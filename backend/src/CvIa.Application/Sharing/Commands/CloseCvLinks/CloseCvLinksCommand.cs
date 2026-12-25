using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Commands.CloseCvLinks;

/// <summary>UC-037 : le CV global supprimé, sa page publique et celle du portfolio (qui en tire le nom et le contact) se ferment.</summary>
public sealed record CloseCvLinksCommand(Guid UserId) : ICommand<CloseCvLinksResponse>;