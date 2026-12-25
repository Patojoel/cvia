using CvIa.Domain.Cv;

namespace CvIa.Domain.JobSearches;

/// <summary>UC-096 R4 : ce qu'on propose de chercher d'après un CV.</summary>
public static class JobSearchSuggestions
{
    public const int MaxJobs = 5;
    public const int MaxTowns = 5;

    /// <summary>Le titre du CV, puis les postes tenus, du plus récent au plus ancien.</summary>
    public static IReadOnlyList<string> Jobs(CvDocument cv)
    {
        ArgumentNullException.ThrowIfNull(cv);
        return Distinct(cv.Experiences.Select(job => job.Title).Prepend(cv.Identity.Headline), MaxJobs);
    }

    /// <summary>La ville du CV, celles de ses postes, puis les villes du pays.</summary>
    public static IReadOnlyList<string> Towns(CvDocument? cv, IReadOnlyList<string> ofCountry) => Distinct(
        (cv is null ? [] : cv.Experiences.Select(job => job.City).Prepend(cv.Identity.City)).Concat(ofCountry), MaxTowns);

    /// <summary>Seulement ce qui peut se chercher tel quel (<see cref="JobSearchRules.Check"/>), une fois chacun.</summary>
    private static List<string> Distinct(IEnumerable<string> texts, int max) => texts
        .Select(JobSearchRules.Searchable)
        .Where(text => text.Length > 0)
        .DistinctBy(text => string.Join(' ', CvWords.Of(text)))
        .Take(max)
        .ToList();
}