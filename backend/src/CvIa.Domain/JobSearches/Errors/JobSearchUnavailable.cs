using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-096 R3 et R13 : pas de fournisseur, en panne, ou budget du mois atteint.</summary>
public sealed class JobSearchUnavailable() : ServiceUnavailableError("JOB_SEARCH_UNAVAILABLE", "La recherche d'offres est indisponible en ce moment.");