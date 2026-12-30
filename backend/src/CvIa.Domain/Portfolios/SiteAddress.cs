using System.Text;
using System.Text.RegularExpressions;

using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Domain.Portfolios;

/// <summary>UC-110 R2, R3 : le nom d'un site dans <c>/portfolio/&lt;nom&gt;</c>.</summary>
public static partial class SiteAddress
{
    public const int MinLength = 3;
    public const int MaxLength = 40;

    private const int MaxCandidates = 50;

    /// <summary>Ces noms passeraient pour les pages du service ; dans une adresse plus longue, ils sont courants (« aide-comptable-awa »).</summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "aide", "api", "compte", "connexion", "contact", "customer-care", "customer-service", "equipe", "help", "inscription", "login",
        "portfolio", "public", "service", "service-client", "service-clients", "team", "www",
    };

    /// <summary>Ces mots servent à se faire passer pour le service ou pour un paiement : refusés aussi au milieu d'une adresse.</summary>
    private static readonly HashSet<string> ReservedWords = new(StringComparer.Ordinal)
    {
        "admin", "administrateur", "administration", "assistance", "billing", "facturation", "moderateur", "moderation", "notchpay",
        "officiel", "official", "paiement", "paiements", "payment", "payments", "securite", "security", "support",
    };

    public static bool IsWellFormed(string? address) =>
        address is { Length: >= MinLength and <= MaxLength } && Shape().IsMatch(address);

    /// <summary>L'adresse telle que le front l'a déjà convertie. Un nom réservé répond comme une adresse prise.</summary>
    public static string Read(string? address)
    {
        if (!IsWellFormed(address))
        {
            throw new PortfolioAddressInvalid();
        }

        return IsReserved(address!) ? throw new PortfolioAddressTaken() : address!;
    }

    private static bool IsReserved(string address) =>
        Reserved.Contains(address)
        || address.Split('-').Any(word => ReservedWords.Contains(word) || word.Contains("cvia", StringComparison.Ordinal))
        || $"-{address}-".Contains("-cv-ia-", StringComparison.Ordinal)
        || $"-{address}-".Contains("-notch-pay-", StringComparison.Ordinal);

    /// <summary>La même conversion que le front : accents et apostrophes retirés, le reste en tirets ; vide si rien d'exploitable.</summary>
    public static string Propose(string? name)
    {
        var plain = (name ?? "").ToLowerInvariant()
            .Replace("œ", "oe", StringComparison.Ordinal)
            .Replace("æ", "ae", StringComparison.Ordinal);
        var address = new StringBuilder();
        foreach (var c in Ignored().Replace(plain.Normalize(NormalizationForm.FormD), ""))
        {
            if (address.Length == MaxLength)
            {
                break;
            }

            if (char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c))
            {
                address.Append(c);
            }
            else if (address.Length > 0 && address[^1] != '-')
            {
                address.Append('-');
            }
        }

        var proposed = address.ToString().TrimEnd('-');
        return proposed.Length < MinLength ? "" : proposed;
    }

    /// <summary>L'adresse puis « -2 », « -3 »… toujours en 40 caractères ; rien à partir d'un nom réservé.</summary>
    public static IEnumerable<string> Candidates(string address)
    {
        if (!IsWellFormed(address) || IsReserved(address))
        {
            yield break;
        }

        for (var number = 1; number <= MaxCandidates; number++)
        {
            var suffix = number == 1 ? "" : FormattableString.Invariant($"-{number}");
            var candidate = address[..Math.Min(address.Length, MaxLength - suffix.Length)].TrimEnd('-') + suffix;
            yield return candidate;
        }
    }

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Shape();

    [GeneratedRegex(@"[\u0300-\u036f'’]", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Ignored();
}