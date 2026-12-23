using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobOffers.Errors;

/// <summary>UC-053 : la fiche est hors des bornes.</summary>
public sealed class JobOfferSheetInvalid() : BusinessRuleViolation("JOB_OFFER_SHEET_INVALID", "Cette fiche contient un champ trop long ou invalide.");