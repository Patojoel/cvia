using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Queries.GetJobSearchOptions;

/// <summary>Ce qu'on propose avant de chercher.</summary>
/// <param name="HasCv">Faux si le candidat n'a pas encore de CV (R2).</param>
/// <param name="CountryCode">Le pays du compte, proposé d'abord.</param>
/// <param name="Jobs">Les métiers du CV, le plus utile d'abord.</param>
/// <param name="Towns">La ville du CV, puis les villes du pays du compte.</param>
/// <param name="Prices">UC-112 R1 : combien d'offres on peut demander, et pour combien de crédits.</param>
/// <param name="ReadyCountries">UC-121 : les pays où notre base sait compter les offres d'avance.</param>
/// <param name="RemainingSearches">Les recherches encore permises sur 24 heures.</param>
/// <param name="RemainingOffers">Les offres encore permises sur 30 jours.</param>
/// <param name="Elsewhere">La recherche chez le fournisseur.</param>
public sealed record JobSearchOptionsReadModel(
    bool HasCv,
    string CountryCode,
    IReadOnlyList<string> Jobs,
    IReadOnlyList<string> Towns,
    IReadOnlyList<JobSearchPrice> Prices,
    IReadOnlyList<string> ReadyCountries,
    int RemainingSearches,
    int RemainingOffers,
    ElsewhereStatus Elsewhere);

/// <param name="IsOpen">Faux sans fournisseur, ou quand son budget est épuisé ou inconnu.</param>
/// <param name="ReopensOn">Le jour du renouvellement quand le budget est épuisé ; absent si la recherche est ouverte ou la date inconnue.</param>
public sealed record ElsewhereStatus(bool IsOpen, DateOnly? ReopensOn);