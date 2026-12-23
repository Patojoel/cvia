using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Queries.GetMyJobOffer;

/// <summary>
/// Une offre du candidat. <see cref="Status"/> : <c>reading</c>, <c>ready</c> ou <c>failed</c> (avec <see cref="ErrorCode"/>, ex.
/// <c>NOT_A_JOB_OFFER</c>). <see cref="Sheet"/> est présente quand l'offre est prête ; <see cref="Version"/> sert à la corriger (UC-053).
/// </summary>
public sealed record JobOfferReadModel(
    Guid Id, string Source, string Status, string? ErrorCode, JobOfferSheet? Sheet, int Version, DateTimeOffset CreatedAt);