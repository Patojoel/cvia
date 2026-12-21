using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>Le lien en clair ne vit que le temps de l'envoi : il porte le jeton, qui ne doit jamais être journalisé.</summary>
public sealed record EmailConfirmationMessage(string Address, string Link, UiLanguage Language)
{
    public override string ToString() => $"EmailConfirmationMessage {{ Language = {Language}, Address = [redacted], Link = [redacted] }}";
}