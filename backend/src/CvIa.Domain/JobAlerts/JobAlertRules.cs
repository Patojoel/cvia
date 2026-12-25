using CvIa.Domain.Cv;
using CvIa.Domain.JobAlerts.Errors;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;

namespace CvIa.Domain.JobAlerts;

/// <summary>Une annonce candidate et son contrat quand on le connaît (vide sinon).</summary>
public sealed record AlertPosting(JobPosting Posting, string ContractType);

/// <summary>UC-103 : les bornes d'une alerte et ce qui la concerne.</summary>
public static class JobAlertRules
{
    public const int MaxAlerts = 3;

    /// <summary>R5 : 10 annonces au plus comparées au CV par jour et par compte.</summary>
    public const int MaxOffersPerDay = 10;

    /// <summary>R3 : la même recherche, pour tous les comptes, ne repart chez le fournisseur qu'après 3 jours.</summary>
    public static readonly TimeSpan ReuseSearchFor = TimeSpan.FromDays(3);

    /// <summary>Une offre d'alerte s'efface après 30 jours.</summary>
    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(30);

    /// <summary>
    /// R3 : les sites d'emploi publics dont une lecture faite pour un candidat peut servir aux autres. Un lien d'un autre site peut être
    /// privé (un document partagé, un espace d'employeur) : il ne sort jamais du compte qui l'a donné. Un sous-domaine non plus.
    /// </summary>
    private static readonly string[] PublicSites =
        ["emploi.cm", "minajobs.net", "jobinfocamer.com", "reliefweb.int", "unjobs.org"];

    private const string LinkedInJobs = "/jobs/view/";
    private const string IndeedJob = "?jk=";

    // Ce qu'une annonce écrit pour chaque contrat, en mots de CvWords (minuscules, sans accents).
    private static readonly Dictionary<string, string[]> ContractWords = new(StringComparer.Ordinal)
    {
        ["cdi"] = ["cdi", "indeterminee", "permanent"],
        ["cdd"] = ["cdd", "determinee"],
        ["internship"] = ["stage", "stagiaire", "internship", "intern"],
        ["freelance"] = ["freelance", "independant", "prestataire"],
        ["temporary"] = ["interim", "interimaire", "temporaire", "temporary"],
    };

    public static JobAlertCriteria Check(JobAlertCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        // Mêmes règles que la recherche payante : ce texte libre part chez un tiers, sans numéro ni adresse.
        var search = JobSearchRules.Check(new JobSearchQuery(criteria.Job, criteria.Town, "", "", null));
        return (criteria.ContractType.Length == 0 || ContractWords.ContainsKey(criteria.ContractType))
            && criteria.MinLevel is OfferFitLevels.VeryClose or OfferFitLevels.Close
                ? criteria with { Job = search.Job, Town = search.Town }
                : throw new JobAlertInvalid();
    }

    /// <summary>
    /// R3 : cette page est une annonce publique d'un site d'emploi connu. Un lien avec des paramètres peut porter le jeton de celui qui l'a
    /// donné, ou mener ailleurs : il n'est jamais partagé, sauf l'annonce d'Indeed, dont l'adresse n'est que cela.
    /// </summary>
    public static bool IsPublicSite(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        var host = uri.Host.StartsWith("www.", StringComparison.Ordinal) ? uri.Host[4..] : uri.Host;
        if (IsCountrySiteOf("indeed.com", host))
        {
            return uri.AbsolutePath == "/viewjob"
                && uri.Query.StartsWith(IndeedJob, StringComparison.Ordinal)
                && uri.Query[IndeedJob.Length..].All(char.IsAsciiLetterOrDigit);
        }

        return uri.Query.Length == 0
            && (Array.Exists(PublicSites, site => host == site)
                || (IsCountrySiteOf("linkedin.com", host) && uri.AbsolutePath.StartsWith(LinkedInJobs, StringComparison.Ordinal)));
    }

    /// <summary>« cm.indeed.com » : le site d'un pays, deux lettres. Tout autre sous-domaine peut être un espace privé ou une redirection.</summary>
    private static bool IsCountrySiteOf(string site, string host) =>
        host == site || (host.Length == site.Length + 3 && host[2] == '.' && host.EndsWith(site, StringComparison.Ordinal));

    /// <summary>Une annonce lue pour un autre candidat : le poste et la ville sont-ils ceux de l'alerte ?</summary>
    public static bool IsAbout(JobAlertCriteria criteria, JobPosting posting)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(posting);
        return CvWords.Says(posting.Title, criteria.Job) && (criteria.Town.Length == 0 || CvWords.Says(posting.Location, criteria.Town));
    }

    /// <summary>R1 : le contrat voulu, ou aucun contrat écrit. Une annonce qui n'en nomme que d'autres est écartée.</summary>
    public static bool FitsContract(JobAlertCriteria criteria, AlertPosting candidate)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentNullException.ThrowIfNull(candidate);
        if (criteria.ContractType.Length == 0)
        {
            return true;
        }

        if (ContractWords.ContainsKey(candidate.ContractType))
        {
            return candidate.ContractType == criteria.ContractType;
        }

        var words = CvWords.Of($"{candidate.Posting.Title}\n{candidate.Posting.Text}").ToHashSet(StringComparer.Ordinal);
        var named = ContractWords.Where(contract => contract.Value.Any(words.Contains)).Select(contract => contract.Key).ToList();
        return named.Count == 0 || named.Contains(criteria.ContractType);
    }

    /// <summary>R4 : l'annonce est assez proche du CV pour être montrée.</summary>
    public static bool IsShown(string minLevel, string level) => OfferFitLevels.RankOf(level) <= OfferFitLevels.RankOf(minLevel);

    /// <summary>L'adresse de l'annonce, pour ne montrer la même qu'une fois.</summary>
    public static string UrlHash(JobPosting posting)
    {
        ArgumentNullException.ThrowIfNull(posting);
        return JobOfferLinks.Hash(posting.Url);
    }
}