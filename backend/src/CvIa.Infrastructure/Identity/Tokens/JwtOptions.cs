using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Tokens;

/// <summary>Section <c>Jwt</c> de la configuration. La clé vient des secrets, jamais d'un appsettings commité.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinSigningKeyBytes = 32;

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    /// <summary>Clé HMAC en base64, d'au moins 32 octets une fois décodée. Exemple : <c>openssl rand -base64 32</c>.</summary>
    [Required]
    public string SigningKey { get; set; } = "";

    /// <summary>Durée de vie du jeton d'accès, en minutes (UC-005 R3).</summary>
    [Range(1, 60)]
    public int AccessTokenMinutes { get; set; } = 15;

    /// <summary>Les octets de la clé, ou <c>null</c> si elle n'est pas du base64 valide d'au moins 32 octets.</summary>
    public byte[]? DecodeSigningKey()
    {
        var buffer = new byte[SigningKey.Length];
        return Convert.TryFromBase64String(SigningKey, buffer, out var written) && written >= MinSigningKeyBytes
            ? buffer[..written]
            : null;
    }
}