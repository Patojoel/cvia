using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// Une annonce telle que notre base la garde : un poste, une empreinte, un dernier jour d'ouverture. Le corps et les champs ne portent
/// aucun contact ; il est à part, et seulement s'il est écrit dans l'annonce (UC-120 R15).
/// </summary>
public sealed record CatalogPosting(
    string CountryCode,
    string Fingerprint,
    bool IsRemote,
    bool IsResidentsOnly,
    DateOnly? PostedOn,
    DateOnly VisibleUntil,
    JobOfferSheet Sheet,
    string Body,
    string? Salary,
    string? Email,
    string? Phone)
{
    public static CatalogPosting From(CatalogReading reading, PostingDraft draft, string pageText, string countryCode, DateOnly firstSeenOn)
    {
        ArgumentNullException.ThrowIfNull(reading);
        ArgumentNullException.ThrowIfNull(draft);
        var body = BodyOf(pageText);
        var contact = JobOfferContacts.Keep(new JobOfferContact(draft.Email ?? "", draft.Phone ?? "", ""), pageText, url: null);
        // UC-120 R4 : sans missions séparées (annonce lue sans IA), les lignes du texte en tiennent lieu.
        var missions = reading.Missions.Count > 0 ? reading.Missions : body.Split('\n');
        var sheet = new JobOfferSheet(
            Short(reading.Title),
            Short(reading.Company),
            Short(reading.Location),
            reading.ContractType,
            [.. missions.Select(line => JobPostings.Clip(line, JobOfferSheetRules.LongText)).Distinct().Take(JobOfferSheetRules.MaxMissions)],
            [.. reading.Skills.Select(Short).Distinct().Take(JobOfferSheetRules.MaxSkills)],
            Education: "",
            Experience: "",
            PostingLanguage.Of(body, draft.Language),
            reading.Deadline);
        return new CatalogPosting(
            countryCode,
            FingerprintOf(countryCode, sheet, body),
            reading.IsRemote,
            reading.IsResidentsOnly,
            reading.PostedOn,
            PostingLifetime.VisibleUntil(reading.Deadline, reading.PostedOn, firstSeenOn),
            sheet,
            body,
            reading.Salary.Length > 0 ? reading.Salary : null,
            contact is { Email.Length: > 0 } ? contact.Email : null,
            contact is { Phone.Length: > 0 } ? contact.Phone : null);
    }

    /// <summary>L'empreinte du poste que l'annonce décrit aujourd'hui. Les anciennes restent, pour qui l'avait obtenue avant.</summary>
    public static string FingerprintOf(string countryCode, JobOfferSheet sheet, string body)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        return PostingFingerprint.Of(countryCode, sheet.Title, sheet.Company, sheet.Location, body);
    }

    /// <summary>L'annonce se dit d'un autre pays que celui de la source.</summary>
    public static bool IsAbroad(PostingDraft draft, string countryCode)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (SourceText.Clean(draft.Country, 100) is not { } written)
        {
            return false;
        }

        var code = written.Length == 2 && CountryNames.IsCountry(written.ToUpperInvariant())
            ? written.ToUpperInvariant()
            : CountryNames.CodeOf(written);
        return code is not null && code != countryCode;
    }

    /// <summary>Les mots cherchés, les contrats nommés, et les marques qui disent qu'un compte a déjà cette offre (UC-121 R12).</summary>
    public IReadOnlyList<string> SearchWords(IReadOnlyList<string> tradeCodes)
    {
        List<string> words = [.. CatalogSearchWords.Of(Sheet.Title, Sheet.Location, tradeCodes)];
        if (CatalogSearchWords.Same(Sheet.Company, Sheet.Location, PostedOn ?? Sheet.Deadline) is { } same)
        {
            words.Add(same);
        }

        words.AddRange(PostingContracts.Named(Sheet.ContractType, $"{Sheet.Title}\n{Body}").Select(CatalogSearchWords.Contract));
        words.AddRange(PostingCopyMarks.Of(CountryCode, Sheet.Title, Sheet.Company, Sheet.Location)?.Blocking ?? []);
        return words;
    }

    private static string Short(string text) => JobPostings.Clip(text, JobOfferSheetRules.ShortText);

    // Nettoyé comme à l'essai, avant d'être écrit ; PostgreSQL refuse le caractère nul.
    private static string BodyOf(string pageText)
    {
        var clean = PostingText.Scrub(pageText.Replace("\0", "", StringComparison.Ordinal));
        return string.Join('\n', clean.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
    }
}