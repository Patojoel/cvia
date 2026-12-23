using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-051 R3 : pas une image JPG, PNG ou WEBP de 10 Mo au plus.</summary>
public sealed class JobOfferImageNotSupported() : BusinessRuleViolation("JOB_OFFER_IMAGE_NOT_SUPPORTED", "Envoyez une image JPG, PNG ou WEBP de 10 Mo au plus.");