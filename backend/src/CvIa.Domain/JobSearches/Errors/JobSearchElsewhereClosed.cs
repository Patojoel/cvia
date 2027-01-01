using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-121 R10 : le budget du fournisseur est épuisé, ou ce qu'il en reste est inconnu. Aucun crédit n'est réservé.</summary>
public sealed class JobSearchElsewhereClosed()
    : BusinessRuleViolation("JOB_SEARCH_ELSEWHERE_CLOSED", "La recherche d'offres est fermée pour le moment. Aucun crédit n'a été pris.");