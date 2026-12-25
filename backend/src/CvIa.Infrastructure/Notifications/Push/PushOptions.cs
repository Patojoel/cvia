using System.Security.Cryptography;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.Infrastructure.Notifications.Push;

/// <summary>
/// Section <c>Push</c> : les clés VAPID (<c>npx web-push generate-vapid-keys</c>). Vides : pas de notifications, l'e-mail prend le relais. La
/// clé privée vient des secrets ; en changer demande à chaque navigateur de se réabonner.
/// </summary>
internal sealed class PushOptions
{
    public const string SectionName = "Push";

    public string? PublicKey { get; set; }

    public string? PrivateKey { get; set; }

    /// <summary>Le contact que les services de notifications peuvent joindre : <c>mailto:…</c> ou <c>https://…</c>.</summary>
    public string? Subject { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(PublicKey) || !string.IsNullOrWhiteSpace(PrivateKey);

    /// <summary>La clé P-256, à partir du point public non compressé (65 octets) et du nombre privé (32 octets), en base64url.</summary>
    public ECDsa CreateKey()
    {
        var point = Base64UrlEncoder.DecodeBytes(PublicKey);
        return ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = point[1..33], Y = point[33..65] },
            D = Base64UrlEncoder.DecodeBytes(PrivateKey),
        });
    }
}

/// <summary>Des clés incomplètes ou qui ne vont pas ensemble se voient au démarrage, pas au premier envoi.</summary>
internal sealed class PushOptionsValidator : IValidateOptions<PushOptions>
{
    public ValidateOptionsResult Validate(string? name, PushOptions options) =>
        !options.IsConfigured || (HasContact(options.Subject) && HasKeys(options))
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Push : PublicKey, PrivateKey (clés VAPID) et Subject (mailto: ou https:) vont ensemble.");

    private static bool HasContact(string? subject) =>
        subject is not null
        && (subject.StartsWith("mailto:", StringComparison.Ordinal) || subject.StartsWith("https://", StringComparison.Ordinal));

    private static bool HasKeys(PushOptions options)
    {
        try
        {
            using var key = options.CreateKey();
            var sample = new byte[] { 1 };
            return key.VerifyData(sample, key.SignData(sample, HashAlgorithmName.SHA256), HashAlgorithmName.SHA256);
        }
        catch (Exception error) when (error is FormatException or CryptographicException or ArgumentException)
        {
            return false;
        }
    }
}