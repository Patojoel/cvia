using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.RenewSession;

/// <summary>Renouvellement de la session (UC-005).</summary>
/// <param name="RefreshToken">Le jeton du cookie <c>cvia_rt</c>, ou <c>null</c> s'il manque.</param>
public sealed record RenewSessionCommand(string? RefreshToken) : ICommand<RenewSessionResponse>
{
    public override string ToString() => nameof(RenewSessionCommand);
}