using System.Security.Cryptography;
using System.Text;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-120 R9 et UC-121 R12 : l'empreinte d'une annonce, faite du pays, du poste, de l'employeur et de la ville. Sans employeur, du pays,
/// du poste, de la ville et du texte entier.
/// </summary>
public static class PostingFingerprint
{
    public static string Of(string countryCode, string title, string company, string location, string text)
    {
        ArgumentNullException.ThrowIfNull(location);
        var post = Post(title);
        var employer = Employer(company);
        var town = Town(location);
        // « | » n'est jamais dans un mot : un champ ne peut pas passer pour son voisin.
        var same = employer.Length > 0 ? $"{countryCode}|{post}|{employer}|{town}" : $"{countryCode}|{post}||{town}|{Joined(CatalogWords.Of(text))}";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(same)));
    }

    /// <summary>
    /// UC-120 R9 : le poste et l'employeur, sans la ville ; <c>null</c> sans employeur. Pour reconnaître la copie d'une annonce qui ne
    /// dit pas sa ville.
    /// </summary>
    public static string? Job(string title, string company) =>
        Employer(company) is { Length: > 0 } employer ? $"{Post(title)}|{employer}" : null;

    private static readonly HashSet<string> NoTowns = ["remote", "teletravail", "distance", "anywhere", "worldwide", "partout"];

    /// <summary>Vrai si le lieu écrit une ville : ni un pays (« Cameroun »), ni « Remote ».</summary>
    public static bool SaysTown(string location)
    {
        var place = (location ?? "").Split(',', '(')[0].Trim();
        return Town(place) is { Length: > 0 } town && !NoTowns.Contains(town) && CountryNames.CodeOf(place) is null;
    }

    internal static string Post(string title)
    {
        var words = CatalogWords.OfTitle(title);
        var rest = AnnouncementLeadIns.Strip(words).Words;
        // Un titre fait d'une seule amorce se garde entier, sinon tous se vaudraient.
        return Joined(rest.Count > 0 ? rest : words);
    }

    internal static string Employer(string company) => Joined(CatalogWords.Of(company));

    // La ville : ce qui précède la région ou le pays, que tous les sites n'écrivent pas.
    internal static string Town(string location) => Joined(CatalogWords.Of(location.Split(',', '(')[0]));

    private static string Joined(IReadOnlyList<string> words) => string.Join(' ', words);
}