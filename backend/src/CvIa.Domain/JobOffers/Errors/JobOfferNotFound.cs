using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>Offre absente ou d'un autre compte (404, jamais 403).</summary>
public sealed class JobOfferNotFound() : NotFoundError("JOB_OFFER_NOT_FOUND", "Cette offre est introuvable.");