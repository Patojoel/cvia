namespace CvIa.Application.Cv.Queries.GetMyCvChoices;

/// <summary>UC-039 : les réponses proposées dans un pays ; des listes vides si rien n'y est préparé (le candidat écrit alors ses réponses).</summary>
/// <param name="Occupations">Les métiers, dans l'ordre d'affichage.</param>
/// <param name="Cities">Les villes.</param>
/// <param name="Degrees">Les diplômes, du premier au plus élevé.</param>
/// <param name="Languages">Les langues parlées dans le pays.</param>
public sealed record CvChoicesReadModel(
    IReadOnlyList<OccupationReadModel> Occupations,
    IReadOnlyList<string> Cities,
    IReadOnlyList<string> Degrees,
    IReadOnlyList<string> Languages);

/// <summary>Un métier proposé.</summary>
/// <param name="Title">Le nom du métier.</param>
/// <param name="FeminineTitle">Sa forme féminine, ou null si elle est la même.</param>
/// <param name="Tasks">Les tâches à cocher.</param>
/// <param name="Skills">Les atouts à cocher.</param>
public sealed record OccupationReadModel(string Title, string? FeminineTitle, IReadOnlyList<string> Tasks, IReadOnlyList<string> Skills);