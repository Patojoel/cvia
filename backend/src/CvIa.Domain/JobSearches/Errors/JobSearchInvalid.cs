using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-096 R12 : un métier vide, ou une ville ou un métier qui contient une adresse, un lien ou un numéro.</summary>
public sealed class JobSearchInvalid() : BusinessRuleViolation("JOB_SEARCH_INVALID", "Écrivez un métier et une ville, sans adresse ni numéro.");