using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.ConfirmEmail;

/// <summary>UC-009 : confirmer l'e-mail par le jeton du lien. Anonyme : le jeton est la preuve.</summary>
/// <param name="Token">Le jeton du lien, jamais journalisé.</param>
public sealed record ConfirmEmailCommand(string Token) : ICommand<ConfirmEmailResponse>
{
    public override string ToString() => "ConfirmEmailCommand { Token = [redacted] }";
}