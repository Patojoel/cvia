using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobOffers;

namespace CvIa.Infrastructure.JobOffers.Reading;

/// <summary>Aucun fournisseur IA : la lecture d'une offre répond <c>AI_UNAVAILABLE</c>.</summary>
internal sealed class UnavailableJobOfferReader : IJobOfferReader
{
    public Task<JobOfferSheet> Read(JobOfferContent content, CancellationToken cancellationToken) => throw new AiUnavailable();
}