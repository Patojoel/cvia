using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-121 R8 : on ne cherche ailleurs qu'une fois par recherche, et seulement s'il manque des offres à payer.</summary>
public sealed class JobSearchElsewhereDone()
    : ConflictError("JOB_SEARCH_ELSEWHERE_DONE", "La recherche ailleurs a déjà été faite, ou il n'y a rien de plus à chercher.");