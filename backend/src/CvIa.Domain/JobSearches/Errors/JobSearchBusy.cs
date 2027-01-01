using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-121 : notre base n'a pas répondu en 2 secondes. Rien n'est débité.</summary>
public sealed class JobSearchBusy() : ServiceUnavailableError("JOB_SEARCH_BUSY", "La recherche est très demandée. Réessayez dans un instant.");