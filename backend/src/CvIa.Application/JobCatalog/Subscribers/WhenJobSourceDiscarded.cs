using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Subscribers;

/// <summary>
/// UC-119 R13 : les annonces écrites avec le texte d'une source écartée partent dans la transaction qui l'écarte. L'étape n'est pas
/// encore écrite : la source est ôtée du compte par son identifiant.
/// </summary>
public sealed class WhenJobSourceDiscarded(ICatalogUpkeep upkeep, CountryReadiness readiness)
    : IDomainEventSubscriber<JobSourceDiscarded>
{
    public async Task Handle(JobSourceDiscarded domainEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        await upkeep.RemoveSourcePostings(domainEvent.SourceId, cancellationToken);
        await readiness.Assess(
            domainEvent.CountryCode, DateOnly.FromDateTime(domainEvent.OccurredAt.UtcDateTime), domainEvent.SourceId,
            cancellationToken);
    }
}