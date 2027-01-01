using CvIa.Domain.Cv;
using CvIa.Domain.JobAlerts.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.Domain.JobAlerts;

/// <summary>UC-103 : les bornes d'une alerte et ce qui la concerne.</summary>
public static class JobAlertRules
{
    public const int MaxAlerts = 3;

    /// <summary>UC-121 A3 : les offres gratuites d'un compte par jour, toutes alertes réunies.</summary>
    public const int MaxOffersPerDay = 3;

    /// <summary>UC-121 A2 : les annonces triées par jour et par compte, en un seul appel à l'assistant.</summary>
    public const int MaxRankedPerDay = 20;

    /// <summary>Une offre d'alerte s'efface après 30 jours.</summary>
    public static readonly TimeSpan KeepFor = TimeSpan.FromDays(30);

    public static JobAlertCriteria Check(JobAlertCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        // Mêmes règles que la recherche payante : ce texte libre part chez un tiers, sans numéro ni adresse.
        var search = JobSearchRules.Check(new JobSearchQuery(criteria.Job, criteria.Town, "", "", null));
        return (criteria.ContractType.Length == 0 || PostingContracts.IsKnown(criteria.ContractType))
            && criteria.MinLevel is OfferFitLevels.VeryClose or OfferFitLevels.Close
                ? criteria with { Job = search.Job, Town = search.Town }
                : throw new JobAlertInvalid();
    }

    /// <summary>R4 : l'annonce est assez proche du CV pour être montrée.</summary>
    public static bool IsShown(string minLevel, string level) => OfferFitLevels.RankOf(level) <= OfferFitLevels.RankOf(minLevel);
}