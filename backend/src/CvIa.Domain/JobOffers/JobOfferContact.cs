using System.Text.RegularExpressions;

namespace CvIa.Domain.JobOffers;

/// <summary>UC-090 R5 : comment joindre l'employeur, tel qu'écrit dans l'annonce. Un texte vide = absent.</summary>
public sealed record JobOfferContact(string Email, string Phone, string Url)
{
    public static JobOfferContact None { get; } = new("", "", "");
}

/// <summary>Un contact lu par l'IA n'est gardé que s'il est bien formé et, quand l'annonce est un texte, s'il y est vraiment écrit.</summary>
public static partial class JobOfferContacts
{
    /// <param name="contact">Le contact proposé par le lecteur.</param>
    /// <param name="text">Le texte de l'annonce, ou <c>null</c> pour une image.</param>
    /// <param name="url">L'adresse de l'annonce donnée par lien, sinon <c>null</c>.</param>
    public static JobOfferContact? Keep(JobOfferContact? contact, string? text, string? url)
    {
        var email = (contact?.Email ?? "").Trim().ToLowerInvariant();
        var phone = NotADigit().Replace(contact?.Phone ?? "", "");
        var hasPlus = (contact?.Phone ?? "").TrimStart() is ['+', ..] or ['0', '0', ..];
        if (!Email().IsMatch(email) || (text is not null && !IsWritten(email, text)))
        {
            email = "";
        }

        if (phone.Length is < 8 or > 17 || (text is not null && !Numbers().Matches(text).Any(n => NotADigit().Replace(n.Value, "").Contains(phone, StringComparison.Ordinal))))
        {
            phone = "";
        }

        var kept = new JobOfferContact(email, phone.Length == 0 ? "" : hasPlus ? "+" + phone.TrimStart('0') : phone, url ?? "");
        return kept == JobOfferContact.None ? null : kept;
    }

    /// <summary>L'adresse entière est dans l'annonce, pas seulement la fin d'une autre.</summary>
    private static bool IsWritten(string email, string text) => Regex.IsMatch(
        text, @"(?<![a-z0-9._%+'\-])" + Regex.Escape(email) + @"(?![a-z0-9\-]|\.[a-z0-9])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <summary>Un numéro d'un seul tenant : chiffres, espaces, points, traits d'union et parenthèses.</summary>
    [GeneratedRegex(@"[0-9][0-9 .\-()\u00A0\u202F]{6,}")]
    private static partial Regex Numbers();

    [GeneratedRegex(@"^[a-z0-9._%+'\-]{1,64}@[a-z0-9.\-]{1,180}\.[a-z]{2,24}\z")]
    private static partial Regex Email();

    [GeneratedRegex("[^0-9]")]
    private static partial Regex NotADigit();
}