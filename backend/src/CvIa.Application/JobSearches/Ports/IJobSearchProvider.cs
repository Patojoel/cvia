using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Ports;

/// <summary>
/// UC-096 : cherche des annonces publiques chez un fournisseur. Il ne reçoit que le métier, la ville, le pays et la langue (R12). En panne ou
/// trop lent : <see cref="Domain.JobSearches.Errors.JobSearchUnavailable"/>. Rien trouvé : une liste vide.
/// </summary>
public interface IJobSearchProvider
{
    /// <summary>R13 : les recherches permises par mois, tous comptes réunis ; 0 si aucun fournisseur n'est branché.</summary>
    int MonthlySearches { get; }

    Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken);
}