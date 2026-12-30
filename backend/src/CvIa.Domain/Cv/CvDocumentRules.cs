using System.Text.RegularExpressions;

using CvIa.Domain.Cv.Errors;

namespace CvIa.Domain.Cv;

/// <summary>
/// Les bornes d'un document de CV : elles protègent la base et l'affichage d'un contenu démesuré, qu'il vienne du candidat ou de l'IA
/// (R7 du PRD). Un document hors bornes est refusé en entier : <see cref="CvDocumentInvalid"/>.
/// </summary>
public static partial class CvDocumentRules
{
    public const int ShortText = 120;
    public const int LongText = 2_000;
    public const int MaxEntries = 30;
    public const int MaxMissions = 15;
    public const int MaxTags = 50;
    public const int MaxReferees = 5;

    /// <summary>Tout le texte d'un CV : quinze pages environ. Au-delà, un seul CV coûterait des centaines de pages d'IA à chaque demande.</summary>
    public const int MaxText = 40_000;

    public static CvDocument Validate(CvDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var identity = document.Identity ?? throw new CvDocumentInvalid();
        Short(identity.FullName, identity.Headline, identity.City, identity.Phone, identity.Email, identity.Nationality, identity.MaritalStatus);
        BirthDate(identity.BirthDate);
        Long(document.Summary);

        Entries(document.Experiences, experience =>
        {
            Short(experience.Title, experience.Company, experience.City);
            Period(experience.Start);
            Period(experience.End);
            Entries(experience.Missions, mission => Long(mission), MaxMissions);
        });
        Entries(document.Educations, education =>
        {
            Short(education.Degree, education.School, education.City);
            Period(education.Year);
        });
        Entries(document.Skills, skill => Short(skill), MaxTags);
        Entries(document.Languages, language => Short(language.Name, language.Level));
        Entries(document.Projects, project =>
        {
            Short(project.Name);
            Long(project.Description);
        });
        Entries(document.Volunteering, volunteering =>
        {
            Short(volunteering.Role, volunteering.Organization);
            Long(volunteering.Description);
        });
        Entries(document.Interests, interest => Short(interest), MaxTags);
        Entries(document.Referees, referee => Short(referee.Name, referee.Role, referee.Organization, referee.Contact), MaxReferees);
        Links(document.Links);
        return TailoredCvRules.FactsOf(document).Length > MaxText ? throw new CvDocumentInvalid() : document;
    }

    /// <summary>UC-108 R1 : des adresses sûres, chacune une fois.</summary>
    private static void Links(IReadOnlyList<CvLink> links)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        Entries(links, link =>
        {
            if (!CvLinks.TryRead(link.Url, out var address) || !seen.Add(CvLinks.Key(address)))
            {
                throw new CvDocumentInvalid();
            }
        }, CvLinks.Max);
    }

    private static void Entries<T>(IReadOnlyList<T>? entries, Action<T> check, int max = MaxEntries)
    {
        if (entries is null || entries.Count > max)
        {
            throw new CvDocumentInvalid();
        }

        foreach (var entry in entries)
        {
            check(entry ?? throw new CvDocumentInvalid());
        }
    }

    private static void Short(params string?[] values)
    {
        foreach (var value in values)
        {
            Bounded(value, ShortText);
        }
    }

    private static void Long(string? value) => Bounded(value, LongText);

    /// <summary>Le caractère nul est refusé ici : PostgreSQL ne sait pas l'enregistrer.</summary>
    private static void Bounded(string? value, int max)
    {
        if (value is null || value.Length > max || value.Contains('\0', StringComparison.Ordinal))
        {
            throw new CvDocumentInvalid();
        }
    }

    private static void Period(string? value)
    {
        Bounded(value, 7);
        if (value!.Length > 0 && !PeriodPattern().IsMatch(value))
        {
            throw new CvDocumentInvalid();
        }
    }

    private static void BirthDate(string? value)
    {
        Bounded(value, 10);
        if (value!.Length > 0 && !BirthDatePattern().IsMatch(value))
        {
            throw new CvDocumentInvalid();
        }
    }

    [GeneratedRegex(@"^(19|20)[0-9]{2}-(0[1-9]|1[0-2])-(0[1-9]|[12][0-9]|3[01])$")]
    private static partial Regex BirthDatePattern();

    [GeneratedRegex(@"^[0-9]{4}(-(0[1-9]|1[0-2]))?$")]
    private static partial Regex PeriodPattern();
}