using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Domain.JobSearches;

/// <summary>Une annonce telle que le fournisseur la donne : un texte non fiable, des liens non vérifiés.</summary>
public sealed record FoundPosting(
    string Title, string Company, string Location, string Text, IReadOnlyList<string> Links, DateOnly? PostedOn, DateOnly? ExpiresOn);

/// <summary>UC-096 : une annonce gardée. <see cref="Url"/> : toujours en <c>https</c>, jamais ouverte par notre serveur ; <see cref="Source"/> : son domaine.</summary>
public sealed record JobPosting(string Title, string Company, string Location, string Text, string Url, string Source, DateOnly? PostedOn)
{
    /// <summary>En dessous, l'annonce ne suffit pas pour adapter un CV (R9).</summary>
    public const int ShortText = 300;

    public bool IsShort => Text.Length < ShortText;

    /// <summary>R8 : le texte à lire pour en faire une offre : le poste, l'employeur et le lieu, puis l'annonce.</summary>
    public string ToOfferText()
    {
        var head = new[] { Title, Company.Length > 0 ? $"Entreprise : {Company}" : "", Location.Length > 0 ? $"Lieu : {Location}" : "", "Offre d'emploi" };
        var text = string.Join('\n', head.Where(line => line.Length > 0).Append(Text));
        return text.Length <= JobOfferRules.MaxText ? text : text[..JobOfferRules.MaxText];
    }
}

/// <summary>UC-096 R5 et R7 : ce qu'on garde des annonces trouvées.</summary>
public static class JobPostings
{
    private const int MaxLine = JobOfferSheetRules.ShortText;

    /// <summary>Ce que les sites écrivent quand l'employeur ne donne pas son nom.</summary>
    private static readonly string[] Unnamed = ["confiden", "anonym", "non precis", "non nomm", "not specified", "undisclosed"];

    /// <summary>
    /// Les annonces de moins de 30 jours encore ouvertes, avec un lien sûr, sans doublon, dans l'ordre du fournisseur. Une annonce sans date
    /// reste : beaucoup de sites n'en donnent pas.
    /// </summary>
    public static IReadOnlyList<JobPosting> Keep(IEnumerable<FoundPosting> found, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(found);
        return found
            .Where(posting => posting.PostedOn is not { } posted || posted >= today.AddDays(-JobSearchRules.MaxAgeDays))
            .Where(posting => posting.ExpiresOn is not { } end || end >= today)
            .Select(Clean)
            .OfType<JobPosting>()
            .GroupBy(KeyOf)
            // La même annonce copiée sur deux sites : on garde le texte le plus complet.
            .Select(same => same.MaxBy(posting => posting.Text.Length)!)
            .Take(JobSearchRules.MaxOffers)
            .ToList();
    }

    private static JobPosting? Clean(FoundPosting found)
    {
        var title = Line(found.Title);
        var url = found.Links.Select(SafeLink).FirstOrDefault(link => link is not null);
        return title.Length == 0 || url is null
            ? null
            : new JobPosting(
                title, CompanyOf(Line(found.Company)), Line(found.Location), TextOf(found.Text), url, SiteOf(url), found.PostedOn);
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

    // Une adresse IP ou « localhost » viserait le réseau du candidat, pas un site d'emploi.
    private static bool IsPublicSite(string link) =>
        new Uri(link) is { HostNameType: UriHostNameType.Dns } uri && uri.Host.Contains('.', StringComparison.Ordinal);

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
        return clean.Length <= MaxLine ? clean : clean[..(MaxLine - 1)].TrimEnd() + "…";
    }

    private static string TextOf(string text)
    {
        var lines = Visible(text).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0);
        var clean = string.Join('\n', lines);
        return clean.Length <= JobOfferRules.MaxText ? clean : clean[..JobOfferRules.MaxText];
    }

    /// <summary>Sans caractère de contrôle ni balise ; le retour à la ligne reste.</summary>
    private static string Visible(string text) =>
        string.Concat((text ?? "").Select(c => c == '\n' ? c : char.IsControl(c) || c is '<' or '>' ? ' ' : c));
}