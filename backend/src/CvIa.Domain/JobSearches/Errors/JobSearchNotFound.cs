using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>Recherche absente, effacée après 30 jours ou d'un autre compte (404, jamais 403).</summary>
public sealed class JobSearchNotFound() : NotFoundError("JOB_SEARCH_NOT_FOUND", "Cette recherche n'existe pas ou plus.");