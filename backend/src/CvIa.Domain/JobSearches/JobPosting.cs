using System.Globalization;
using System.Text;

using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Domain.JobSearches;

/// <summary>Une annonce telle que le fournisseur la donne : un texte non fiable, des liens non vérifiés.</summary>
public sealed record FoundPosting(
    string Title, string Company, string Location, string Text, IReadOnlyList<string> Links, DateOnly? PostedOn, DateOnly? ExpiresOn,
    bool IsRemote = false);

/// <summary>UC-096 : une annonce gardée. <see cref="Url"/> : toujours en <c>https</c>, jamais ouverte par notre serveur ; <see cref="Source"/> : son domaine.</summary>
public sealed record JobPosting(string Title, string Company, string Location, string Text, string Url, string Source, DateOnly? PostedOn)
{
    /// <summary>UC-112 R5 : le poste se fait à distance. Faux aussi quand l'annonce n'en dit rien.</summary>
    public bool IsRemote { get; init; }

    /// <summary>R6 : ce que l'assistant en lit pour la comparer au CV.</summary>
    public OfferBrief ToBrief() => new(Title, Company, Text, Location, IsRemote);

    /// <summary>En dessous, l'annonce ne suffit pas pour adapter un CV (R9).</summary>
    public const int ShortText = 300;

    public bool IsShort => Text.Length < ShortText;

    /// <summary>R8 : le texte à lire pour en faire une offre : le poste, l'employeur et le lieu, puis l'annonce.</summary>
    public string ToOfferText()
    {
        var head = new[] { Title, Company.Length > 0 ? $"Entreprise : {Company}" : "", Location.Length > 0 ? $"Lieu : {Location}" : "", "Offre d'emploi" };
        var text = string.Join('\n', head.Where(line => line.Length > 0).Append(Text));
        return JobPostings.Clip(text, JobOfferRules.MaxText);
    }
}

/// <summary>UC-096 R5 et R7 : ce qu'on garde des annonces trouvées.</summary>
public static class JobPostings
{
    private const int MaxLine = JobOfferSheetRules.ShortText;

    /// <summary>Ce que les sites écrivent quand l'employeur ne donne pas son nom.</summary>
    private static readonly string[] Unnamed = ["confiden", "anonym", "non precis", "non nomm", "not specified", "undisclosed"];

    /// <summary>Des noms qui ne valent que sur le réseau de la personne : sa box, son imprimante, son entreprise.</summary>
    private static readonly string[] PrivateNames = [".localhost", ".local", ".lan", ".internal", ".home.arpa"];

    /// <summary>
    /// Les annonces de la période encore ouvertes, avec un lien sûr, sans doublon, dans l'ordre des sources, <c>query.Offers</c> au plus. Une
    /// annonce sans date reste, car beaucoup de sites n'en donnent pas ; elle passe après les autres si le candidat a choisi ses dates
    /// (UC-112 R7). Une annonce dont l'adresse est dans <paramref name="known"/> est déjà dans ses offres : il ne la paie pas deux fois (R2).
    /// </summary>
    public static IReadOnlyList<JobPosting> Keep(
        IEnumerable<FoundPosting> found, JobSearchQuery query, DateOnly today, IReadOnlyCollection<string>? known = null)
    {
        ArgumentNullException.ThrowIfNull(found);
        ArgumentNullException.ThrowIfNull(query);
        return found
            .Where(posting => posting.PostedOn is not { } posted || (posted >= query.Since(today) && (query.To is not { } to || posted <= to)))
            .Where(posting => posting.ExpiresOn is not { } end || end >= today)
            .Where(posting => posting.IsRemote || !query.IsRemote)
            .Select(Clean)
            .OfType<JobPosting>()
            .GroupBy(KeyOf)
            .Where(same => known is null || !same.Any(posting => known.Contains(posting.Url)))
            .Select(Fullest)
            // Deux titres différents à la même adresse : une seule page à lire, donc une seule offre payée.
            .DistinctBy(posting => posting.Url)
            .OrderBy(posting => query.HasPeriod && posting.PostedOn is null)
            .Take(query.Offers)
            .ToList();
    }

    /// <summary>La même annonce copiée sur deux sites : le texte le plus complet, avec la date et le télétravail que l'autre donne.</summary>
    private static JobPosting Fullest(IEnumerable<JobPosting> same)
    {
        var copies = same.ToList();
        var fullest = copies.MaxBy(posting => posting.Text.Length)!;
        return fullest with
        {
            PostedOn = fullest.PostedOn ?? copies.Select(posting => posting.PostedOn).FirstOrDefault(date => date is not null),
            IsRemote = copies.Exists(posting => posting.IsRemote),
        };
    }

    private static JobPosting? Clean(FoundPosting found)
    {
        var title = Line(found.Title);
        var url = found.Links.Select(SafeLink).FirstOrDefault(link => link is not null);
        return title.Length == 0 || url is null
            ? null
            : new JobPosting(
                title, CompanyOf(Line(found.Company)), Line(found.Location), TextOf(found.Text), url, SiteOf(url), found.PostedOn)
            {
                IsRemote = found.IsRemote,
            };
    }

    /// <summary>Le vrai domaine du lien : le nom de site que donne une annonce peut mentir.</summary>
    public static string SiteOf(string url)
    {
        var host = new Uri(url).Host;
        return host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
    }

    private static string? SafeLink(string raw)
    {
        try
        {
            return JobOfferLinks.Normalize(raw) is var link && link.StartsWith("https://", StringComparison.Ordinal) && IsPublicSite(link) ? link : null;
        }
        catch (JobOfferLinkInvalid)
        {
            return null;
        }
    }

    // Une adresse IP ou un nom privé viserait le réseau du candidat, pas un site d'emploi. Un vrai domaine finit par une lettre au moins et ne
    // commence jamais sa fin par un chiffre : « 192.168.1.1. » ou « 0x7f.0.0.0x1 » est un nom pour .NET, une adresse IP pour un navigateur.
    private static bool IsPublicSite(string link)
    {
        var host = new Uri(link).Host.TrimEnd('.');
        return Uri.CheckHostName(host) == UriHostNameType.Dns
            && host.LastIndexOf('.') is var dot and > 0
            && !char.IsAsciiDigit(host[dot + 1])
            && !PrivateNames.Any(name => host.EndsWith(name, StringComparison.Ordinal));
    }

    private static string CompanyOf(string company)
    {
        var plain = string.Join(' ', CvWords.Of(company));
        return plain is "" or "entreprise" or "company" || Unnamed.Any(word => plain.Contains(word, StringComparison.Ordinal)) ? "" : company;
    }

    private static string KeyOf(JobPosting posting) => string.Join(
        '|',
        string.Join(' ', CvWords.Of(posting.Title)),
        // Sans employeur, deux annonces au même titre ne sont les mêmes que si leur texte commence pareil.
        string.Join(' ', posting.Company.Length > 0 ? CvWords.Of(posting.Company) : CvWords.Of(posting.Text).Take(12)));

    private static string Line(string text)
    {
        var clean = string.Join(' ', Visible(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return clean.Length <= MaxLine ? clean : Clip(clean, MaxLine - 1).TrimEnd() + "…";
    }

    private static string TextOf(string text)
    {
        var lines = Visible(text).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0);
        return Clip(string.Join('\n', lines), JobOfferRules.MaxText);
    }

    /// <summary>Le début du texte, sans couper un caractère en deux : une moitié d'émoji ne s'écrit pas en base.</summary>
    internal static string Clip(string text, int max) =>
        text.Length <= max ? text : text[..(char.IsHighSurrogate(text[max - 1]) ? max - 1 : max)];

    /// <summary>
    /// Ce que la personne verrait : ni caractère invisible (il cacherait une consigne ou retournerait le texte), ni moitié de caractère. Une
    /// balise ou un caractère de contrôle devient une espace ; le retour à la ligne reste.
    /// </summary>
    private static string Visible(string? text)
    {
        var visible = new StringBuilder();
        foreach (var rune in (text ?? "").EnumerateRunes())
        {
            if (rune == Rune.ReplacementChar || Rune.GetUnicodeCategory(rune) == UnicodeCategory.Format)
            {
                continue;
            }

            visible.Append(rune.Value != '\n' && (Rune.IsControl(rune) || rune.Value is '<' or '>') ? " " : rune.ToString());
        }

        return visible.ToString();
    }
}