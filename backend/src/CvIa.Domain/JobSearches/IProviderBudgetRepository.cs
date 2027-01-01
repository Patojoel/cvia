namespace CvIa.Domain.JobSearches;

/// <summary>UC-121 R10 : le budget du fournisseur, commun à tous les comptes.</summary>
public interface IProviderBudgetRepository
{
    Task<ProviderBudget?> Find(string provider, CancellationToken cancellationToken);

    /// <summary>Comme <see cref="Find"/>, la ligne restant verrouillée jusqu'à la fin de la transaction.</summary>
    Task<ProviderBudget?> Lock(string provider, CancellationToken cancellationToken);

    /// <summary>
    /// Les recherches que la dépense lue peut ignorer, candidats et alertes, tous comptes réunis : demandées ou terminées depuis
    /// <paramref name="since"/>, ou demandées depuis <paramref name="pendingSince"/> et pas encore terminées.
    /// </summary>
    Task<int> CountSearchesSince(DateTimeOffset since, DateTimeOffset pendingSince, CancellationToken cancellationToken);

    Task Save(ProviderBudget budget, CancellationToken cancellationToken);
}