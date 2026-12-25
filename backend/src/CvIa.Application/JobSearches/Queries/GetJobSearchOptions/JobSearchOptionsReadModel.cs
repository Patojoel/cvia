namespace CvIa.Application.JobSearches.Queries.GetJobSearchOptions;

/// <summary>Ce qu'on propose avant de chercher.</summary>
/// <param name="IsOpen">Faux sans fournisseur ou quand le budget du mois est atteint : la recherche ne se propose pas.</param>
/// <param name="Credits">Le prix d'une recherche.</param>
/// <param name="HasCv">Faux si le candidat n'a pas encore de CV (R2).</param>
/// <param name="CountryCode">Le pays du compte, où l'on cherche.</param>
/// <param name="Jobs">Les métiers du CV, le plus utile d'abord.</param>
/// <param name="Towns">La ville du CV, puis les villes du pays.</param>
public sealed record JobSearchOptionsReadModel(
    bool IsOpen, int Credits, bool HasCv, string CountryCode, IReadOnlyList<string> Jobs, IReadOnlyList<string> Towns);