using System.Security.Cryptography;
using System.Text;

using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Domain.JobOffers;

/// <summary>
/// UC-052 : l'adresse d'une offre. Seuls <c>http</c> et <c>https</c> sur leur port par défaut sont acceptés, sans identifiants. L'adresse
/// normalisée (schéma et hôte en minuscules, sans fragment ni paramètres de suivi) sert de clé à la lecture partagée (R5, R12 du PRD).
/// </summary>
public static class JobOfferLinks
{
    public const int MaxLength = 2_048;

    /// <summary>R5 : une lecture partagée est réutilisée pendant 30 jours.</summary>
    public static readonly TimeSpan ReuseFor = TimeSpan.FromDays(30);

    private static readonly string[] TrackingPrefixes = ["utm_", "fbclid", "gclid", "mc_", "igshid"];

    public static string Normalize(string raw)
    {
        var text = raw.Trim();
        if (text.Length is 0 or > MaxLength
            || !Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
            || uri.UserInfo.Length > 0
            || !uri.IsDefaultPort
            || uri.Host.Length == 0)
        {
            throw new JobOfferLinkInvalid();
        }

        var query = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(pair => !TrackingPrefixes.Any(prefix => pair.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        var path = uri.AbsolutePath.Length > 1 ? uri.AbsolutePath.TrimEnd('/') : "/";
        var normalized = $"{uri.Scheme}://{HostOf(uri)}{path}{(query.Count > 0 ? "?" + string.Join('&', query) : "")}";
        // Ce qui ne se relit pas n'est l'adresse d'aucune offre : une IPv6 perd ses crochets dans IdnHost, un accent prend six caractères.
        return normalized.Length <= MaxLength && Uri.TryCreate(normalized, UriKind.Absolute, out _) ? normalized : throw new JobOfferLinkInvalid();
    }

    /// <summary>Un hôte que <c>Uri</c> accepte peut n'avoir aucune forme DNS (caractère invisible, nom trop long).</summary>
    private static string HostOf(Uri uri)
    {
        try
        {
            return uri.IdnHost.ToLowerInvariant();
        }
        catch (UriFormatException)
        {
            throw new JobOfferLinkInvalid();
        }
    }

    /// <summary>La clé de la lecture partagée : SHA-256 de l'adresse normalisée, en hexadécimal.</summary>
    public static string Hash(string normalizedUrl) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedUrl)));
}