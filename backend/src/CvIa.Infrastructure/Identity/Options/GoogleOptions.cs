using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>
/// Section <c>Google</c>. <c>ClientId</c> et <c>ClientSecret</c> (secret : user-secrets ou coffre) font passer au vrai Google ;
/// sans eux, Development et Test utilisent un fake, et tout autre environnement refuse de démarrer.
/// </summary>
public sealed class GoogleOptions
{
    public const string SectionName = "Google";

    public string? ClientId { get; set; }

    public string? ClientSecret { get; set; }

    /// <summary>L'adresse de retour, telle que déclarée dans la console Google (celle que le navigateur atteint, donc le proxy du front en local).</summary>
    [Required]
    public string RedirectUri { get; set; } = "";

    public bool HasCredentials => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}