using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-096 R13 : 3 recherches sans résultat, donc rendues, sur les dernières 24 heures.</summary>
public sealed class JobSearchEmptyLimit() : BusinessRuleViolation("JOB_SEARCH_EMPTY_LIMIT", "Vos 3 dernières recherches n'ont rien donné. Réessayez demain, avec un métier plus courant ou tout le pays.");