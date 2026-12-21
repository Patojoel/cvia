using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Section <c>Identity:Secrets</c>, issue des secrets (jamais d'un appsettings commité).</summary>
public sealed class IdentitySecretsOptions
{
    public const string SectionName = "Identity:Secrets";
    public const int MinHashingKeyBytes = 32;

    /// <summary>Clé HMAC des empreintes, en base64, 32 octets au moins. Elle ne change jamais sans plan de migration.</summary>
    [Required]
    public string HashingKey { get; set; } = "";

    public byte[]? DecodeHashingKey()
    {
        var buffer = new byte[HashingKey.Length];
        return Convert.TryFromBase64String(HashingKey, buffer, out var written) && written >= MinHashingKeyBytes
            ? buffer[..written]
            : null;
    }
}