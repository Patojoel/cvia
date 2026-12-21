using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.LogOut;

/// <summary>Déconnexion de la session du jeton présenté (UC-006).</summary>
/// <param name="RefreshToken">Le jeton du cookie <c>cvia_rt</c>, ou <c>null</c> s'il manque.</param>
public sealed record LogOutCommand(string? RefreshToken) : ICommand<LogOutResponse>, IRetriedOnConcurrencyConflict
{
    public override string ToString() => nameof(LogOutCommand);
}