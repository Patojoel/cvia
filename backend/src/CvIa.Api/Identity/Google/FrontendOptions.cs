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

    /// <summary>UC-103 : l'écran que les messages du jour ouvrent.</summary>
    public string AlertsUrl => Combine("/app/alerts");

    public string EmailConfirmationUrl(string token) => $"{Combine("/email/confirm")}?token={Uri.EscapeDataString(token)}";

    public string AuthErrorUrl(string code) => $"{Combine("/auth")}?error={Uri.EscapeDataString(code)}";

    /// <summary>UC-013, UC-010 : le retour vers le profil, avec un résultat (<c>google=linked</c>) ou un code de refus.</summary>
    public string ProfileUrl(string query) => $"{Combine("/app/profile")}?{query}";

    private string Combine(string path) => BaseUrl.TrimEnd('/') + path;
}