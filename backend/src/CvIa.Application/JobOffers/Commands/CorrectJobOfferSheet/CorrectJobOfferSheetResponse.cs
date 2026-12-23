using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Commands.CorrectJobOfferSheet;

/// <summary>La fiche telle qu'enregistrée (nettoyée) et la nouvelle version de l'offre.</summary>
public sealed record CorrectJobOfferSheetResponse(Guid OfferId, int Version, JobOfferSheet Sheet);