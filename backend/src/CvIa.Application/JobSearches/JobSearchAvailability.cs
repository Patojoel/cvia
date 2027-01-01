using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches;

/// <param name="HasProvider">Faux : aucun fournisseur n'est branché.</param>
/// <param name="IsOpen">Vrai si le budget lu paie une recherche entière.</param>
/// <param name="ReopensOn">Rempli seulement quand la dépense lue épuise le budget : le jour où il est renouvelé.</param>
public sealed record SearchAvailability(bool HasProvider, bool IsOpen, DateOnly? ReopensOn);

/// <summary>UC-121 R10 : la recherche est ouverte s'il y a un fournisseur et si le budget lu paie une recherche entière.</summary>
public sealed class JobSearchAvailability(IProviderUsage usage, IProviderBudgetRepository budgets, TimeProvider clock)
{
    public Task<SearchAvailability> Read(CancellationToken cancellationToken) => Check(budgets.Find, cancellationToken);

    /// <summary>Avant de lancer une recherche : deux demandes passent l'une après l'autre, la seconde compte la première.</summary>
    public Task<SearchAvailability> Reserve(CancellationToken cancellationToken) => Check(budgets.Lock, cancellationToken);

    private async Task<SearchAvailability> Check(
        Func<string, CancellationToken, Task<ProviderBudget?>> read, CancellationToken cancellationToken)
    {
        if (usage.Allowance is not { } allowance)
        {
            return new SearchAvailability(HasProvider: false, IsOpen: false, ReopensOn: null);
        }

        if (await Known(read, cancellationToken) is not { } budget)
        {
            return new SearchAvailability(HasProvider: true, IsOpen: false, ReopensOn: null);
        }

        if (budget.Covers(allowance, await Launched(budget, cancellationToken)))
        {
            return new SearchAvailability(HasProvider: true, IsOpen: true, ReopensOn: null);
        }

        // Court seulement à cause de recherches pas encore facturées : la prochaine lecture peut rouvrir, aucune date ne serait sûre.
        var isSpent = !budget.Covers(allowance, launched: 0);
        return new SearchAvailability(HasProvider: true, IsOpen: false, isSpent ? budget.ReopensOn : null);
    }

    private async Task<ProviderBudget?> Known(
        Func<string, CancellationToken, Task<ProviderBudget?>> read, CancellationToken cancellationToken) =>
        await read(ProviderBudget.Apify, cancellationToken) is { } budget && budget.IsKnownAt(clock.GetUtcNow()) ? budget : null;

    private Task<int> Launched(ProviderBudget budget, CancellationToken cancellationToken) => budgets.CountSearchesSince(
        budget.CountsSearchesFrom, clock.GetUtcNow() - ProviderBudget.PendingSearchCountsFor, cancellationToken);
}