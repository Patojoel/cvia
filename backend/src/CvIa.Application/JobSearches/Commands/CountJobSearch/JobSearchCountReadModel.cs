using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.CountJobSearch;

/// <summary>UC-121 : ce qu'on dit avant de payer. Seulement des nombres.</summary>
/// <param name="IsReady">Le pays est prêt ; pour « partout », au moins un pays l'est.</param>
/// <param name="Offers">Les annonces ouvertes qui correspondent, pas encore obtenues ; 0 si le pays n'est pas prêt.</param>
/// <param name="ResidentsOnly">Parmi elles, celles réservées aux citoyens ou résidents (R15).</param>
/// <param name="Prices">Ce qu'on peut acheter. Pays pas prêt : le tarif.</param>
/// <param name="Elsewhere">Ce qu'on pourrait chercher ailleurs après avoir pris les offres prêtes.</param>
/// <param name="WholeCountry">Les offres dans tout le pays, seulement quand <paramref name="Offers"/> vaut 0.</param>
/// <param name="LongerPeriod">Les offres sur 60 jours, seulement quand <paramref name="Offers"/> vaut 0.</param>
/// <param name="PreviousSearchId">La dernière recherche identique, quand <paramref name="Offers"/> vaut 0 et qu'elle a donné des offres.</param>
public sealed record JobSearchCountReadModel(
    bool IsReady,
    int Offers,
    int ResidentsOnly,
    IReadOnlyList<JobSearchPrice> Prices,
    CountElsewhere Elsewhere,
    int WholeCountry,
    int LongerPeriod,
    Guid? PreviousSearchId);

/// <param name="IsOpen">Faux sans fournisseur, ou quand son budget est épuisé ou inconnu.</param>
/// <param name="ReopensOn">Le jour du renouvellement quand le budget est épuisé.</param>
/// <param name="Offers">0 quand il n'y a rien à proposer.</param>
/// <param name="MaxCredits">Le prix maximum ; ce qui n'est pas trouvé est rendu.</param>
public sealed record CountElsewhere(bool IsOpen, DateOnly? ReopensOn, int Offers, int MaxCredits);