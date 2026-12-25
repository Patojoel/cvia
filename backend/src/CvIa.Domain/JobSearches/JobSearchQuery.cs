using System.Security.Cryptography;
using System.Text;

using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Domain.JobSearches;

/// <summary>
/// UC-096 : ce qu'on cherche. Seuls <see cref="Job"/>, <see cref="Town"/>, le pays et la langue partent chez le fournisseur (R12).
/// <see cref="Town"/> vide = tout le pays ; <see cref="TailoredCvId"/> vide = le CV global.
/// </summary>
public sealed record JobSearchQuery(string Job, string Town, string CountryCode, string Language, Guid? TailoredCvId)
{
    /// <summary>R10 : deux recherches au même résumé sont la même recherche, quels que soient la casse, les accents et les pluriels.</summary>
    public string Hash()
    {
        var text = string.Join('|', string.Join(' ', CvWords.Of(Job)), string.Join(' ', CvWords.Of(Town)), CountryCode, Language, TailoredCvId);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}

/// <summary>Les recherches d'un compte : sur 24 heures, celles restées sans résultat sur 24 heures, et sur 30 jours.</summary>
public sealed record JobSearchCounts(int InDay, int EmptyInDay, int InMonth);

/// <summary>UC-096 : le prix et les bornes d'une recherche.</summary>
public static class JobSearchRules
{
    public const int Credits = 2;

    /// <summary>R5 : 10 offres au plus, de moins de 30 jours.</summary>
    public const int MaxOffers = 10;

    public const int MaxAgeDays = 30;

    /// <summary>R13 : 10 recherches sur les dernières 24 heures, par compte.</summary>
    public const int DailyLimit = 10;

    /// <summary>R13 : 30 recherches par compte sur 30 jours ; le budget du service est commun à tous.</summary>
    public const int MonthlyLimit = 30;

    /// <summary>R13 : 3 recherches sans résultat par jour. Leurs crédits sont rendus, mais le fournisseur a été payé.</summary>
    public const int DailyEmptyLimit = 3;

    /// <summary>R10 et R13 : la même recherche se rouvre pendant 24 heures ; les recherches du jour se comptent sur 24 heures.</summary>
    public static readonly TimeSpan Day = TimeSpan.FromHours(24);

    /// <summary>Une recherche et ses offres s'effacent après 30 jours ; le budget du mois se compte sur la même durée.</summary>
    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(30);

    private const int MaxJob = 80;
    private const int MaxTown = 60;

    /// <summary>« Responsable des ressources humaines et de la paie » en a 4 ; au-delà, ce n'est plus un métier.</summary>
    private const int MaxJobWords = 6;

    /// <summary>« Comptable niveau 2 » passe, un numéro de téléphone non.</summary>
    private const int MaxDigits = 4;

    /// <summary>R12 : un métier et une ville, sans adresse, sans lien et sans numéro : ce champ libre part chez un tiers.</summary>
    public static JobSearchQuery Check(JobSearchQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        var job = Clean(query.Job, MaxJob);
        var town = Clean(query.Town, MaxTown);
        var isAsked = CvWords.Of(job).Count() is > 0 and <= MaxJobWords && (town.Length > 0 || string.IsNullOrWhiteSpace(query.Town));
        return isAsked ? query with { Job = job, Town = town } : throw new JobSearchInvalid();
    }

    /// <summary>R13 : refuse la 11e recherche du jour, la 31e du mois et la 4e après trois recherches vides.</summary>
    public static void CheckLimits(JobSearchCounts done)
    {
        ArgumentNullException.ThrowIfNull(done);
        if (done.InDay >= DailyLimit)
        {
            throw new JobSearchDailyLimit();
        }

        if (done.EmptyInDay >= DailyEmptyLimit)
        {
            throw new JobSearchEmptyLimit();
        }

        if (done.InMonth >= MonthlyLimit)
        {
            throw new JobSearchMonthlyLimit();
        }
    }

    /// <summary>Le texte s'il peut servir de métier à chercher, vide sinon.</summary>
    public static string Searchable(string text) => Clean(text, MaxJob);

    /// <summary>
    /// Des lettres, des chiffres simples et la ponctuation d'un nom de métier ; le reste devient une espace. Un tiret en tête de mot, un
    /// guillemet ou une parenthèse changerait le sens de la recherche chez le fournisseur.
    /// </summary>
    private static string Clean(string text, int max)
    {
        var line = SafeText.Line(text, max, numbers: true);
        if (line.Count(char.IsNumber) > MaxDigits)
        {
            return "";
        }

        var plain = string.Concat(line.Select(c => char.IsLetter(c) || char.IsAsciiDigit(c) || c is '\'' or '’' or '-' or '/' or '+' or '#' or '.' or '&' or ',' ? c : ' '));
        return string.Join(' ', plain.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => word.TrimStart('-')).Where(word => word.Length > 0));
    }
}