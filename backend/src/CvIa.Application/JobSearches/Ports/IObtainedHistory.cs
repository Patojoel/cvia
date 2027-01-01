using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Ports;

/// <summary>Une offre déjà donnée à un compte par une recherche ou montrée par une alerte. <see cref="CountryCode"/> vide : « partout ».</summary>
public sealed record PastOffer(Guid Id, Guid UserId, string CountryCode, JobPosting Posting, DateTimeOffset ObtainedAt);

public interface IObtainedHistory
{
    /// <summary>Les offres après <paramref name="after"/>, dans l'ordre des ids, tous comptes confondus.</summary>
    Task<IReadOnlyList<PastOffer>> Read(bool fromAlerts, Guid after, int take, CancellationToken cancellationToken);
}