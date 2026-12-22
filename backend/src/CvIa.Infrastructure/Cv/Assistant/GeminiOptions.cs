using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// Section <c>Ai:Gemini</c>. Avec une clé, l'assistant passe par Gemini (prioritaire sur l'assistant scripté). La clé vit dans
/// <c>dotnet user-secrets</c> en local et dans le coffre de l'hébergeur ailleurs, jamais dans un appsettings commité.
/// </summary>
internal sealed class GeminiOptions
{
    public const string SectionName = "Ai:Gemini";

    public string? ApiKey { get; set; }

    [Required]
    [MinLength(1)]
    public string Model { get; set; } = "gemini-3.5-flash-lite";

    /// <summary>UC-046 : le modèle qui retouche les photos (payant : l'offre gratuite n'y donne pas accès).</summary>
    [Required]
    [MinLength(1)]
    public string ImageModel { get; set; } = "gemini-3.1-flash-image";

    /// <summary>Délai maximal d'un appel.</summary>
    [Range(5, 300)]
    public int TimeoutSeconds { get; set; } = 60;
}