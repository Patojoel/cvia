using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Ports;

/// <summary>
/// Les métiers écrits par les candidats qui n'ont rien trouvé, sans dire lesquels. Seulement ceux d'au moins
/// <see cref="EmptySearch.AccountsToLearn"/> comptes : un seul n'apprend rien à tous, et un nom de personne ne part pas à l'IA.
/// </summary>
public interface IEmptySearchJobs
{
    /// <summary>Cherchés depuis <paramref name="day"/>, chacun une fois, celui de plus de comptes d'abord.</summary>
    Task<IReadOnlyList<string>> Since(DateOnly day, int take, CancellationToken cancellationToken);
}