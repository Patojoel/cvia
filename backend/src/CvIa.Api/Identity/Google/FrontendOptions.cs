using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Identity.Google;

/// <summary>
/// Section <c>Frontend</c> : l'adresse publique du front. Les redirections de la connexion Google en partent, jamais d'un paramètre
/// de la requête (pas de redirection ouverte).
/// </summary>
public sealed class FrontendOptions
{
    public const string SectionName = "Frontend";

    [Required]
    public string BaseUrl { get; set; } = "";

    public string AppUrl => Combine("/app");

    public string EmailConfirmationUrl(string token) => $"{Combine("/email/confirm")}?token={Uri.EscapeDataString(token)}";

    public string AuthErrorUrl(string code) => $"{Combine("/auth")}?error={Uri.EscapeDataString(code)}";

    private string Combine(string path) => BaseUrl.TrimEnd('/') + path;
}