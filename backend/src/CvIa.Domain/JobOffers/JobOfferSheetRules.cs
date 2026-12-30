using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Domain.JobOffers;

/// <summary>Les bornes d'une fiche d'offre (R7 du PRD : une sortie IA hors bornes est refusée ; une correction aussi).</summary>
public static class JobOfferSheetRules
{
    public const int ShortText = 120;
    public const int LongText = 600;
    public const int MaxMissions = 20;
    public const int MaxSkills = 30;

    public static readonly IReadOnlyList<string> ContractTypes = ["cdi", "cdd", "internship", "freelance", "temporary", "other"];

    public static readonly IReadOnlyList<string> Languages = ["fr", "en"];

    /// <summary>La fiche nettoyée (espaces, lignes vides), ou <see cref="JobOfferSheetInvalid"/>.</summary>
    public static JobOfferSheet Validate(JobOfferSheet sheet)
    {
        var clean = sheet with
        {
            Title = sheet.Title.Trim(),
            Company = sheet.Company.Trim(),
            Location = sheet.Location.Trim(),
            ContractType = sheet.ContractType.Trim().ToLowerInvariant(),
            Missions = Lines(sheet.Missions),
            Skills = Lines(sheet.Skills).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            Education = sheet.Education.Trim(),
            Experience = sheet.Experience.Trim(),
            Language = sheet.Language.Trim().ToLowerInvariant(),
        };

        var valid = Short(clean.Title) && Short(clean.Company) && Short(clean.Location)
            && (clean.ContractType.Length == 0 || ContractTypes.Contains(clean.ContractType))
            && clean.Missions.Count <= MaxMissions && clean.Missions.All(Long)
            && clean.Skills.Count <= MaxSkills && clean.Skills.All(Short)
            && Long(clean.Education) && Long(clean.Experience)
            && Languages.Contains(clean.Language);
        return valid ? clean : throw new JobOfferSheetInvalid();
    }

    /// <summary>Ce que la fiche dit du poste, une ligne par élément.</summary>
    public static string TextOf(JobOfferSheet sheet) =>
        string.Join('\n', new[] { sheet.Title }.Concat(sheet.Missions).Concat(sheet.Skills).Append(sheet.Education).Append(sheet.Experience));

    /// <summary>Le titre par défaut d'un CV adapté (UC-060 R9) : « Poste · Entreprise ».</summary>
    public static string TitleOf(JobOfferSheet sheet) =>
        string.Join(" · ", new[] { sheet.Title, sheet.Company }.Where(part => part.Length > 0));

    private static List<string> Lines(IReadOnlyList<string> lines) =>
        lines.Select(line => line.Trim()).Where(line => line.Length > 0).ToList();

    private static bool Short(string text) => text.Length <= ShortText;

    private static bool Long(string text) => text.Length <= LongText;
}