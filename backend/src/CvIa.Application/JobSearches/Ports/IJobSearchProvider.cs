using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Ports;

/// <summary>
/// UC-096, UC-112 : cherche des annonces publiques chez un fournisseur. Il ne reçoit que la demande, sans rien du candidat (R11). En panne ou
/// trop lent : <see cref="Domain.JobSearches.Errors.JobSearchUnavailable"/>. Rien trouvé : une liste vide.
/// </summary>
public interface IJobSearchProvider
{
    Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken);
}