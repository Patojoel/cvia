using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>
/// UC-096 R13 : trop de recherches sans résultat, donc rendues, sur 24 heures ou sur 30 jours, les recherches encore en cours comptant pour
/// le jour. Le fournisseur est payé quand même.
/// </summary>
public sealed class JobSearchEmptyLimit() : BusinessRuleViolation(
    "JOB_SEARCH_EMPTY_LIMIT",
    "Trop de recherches sans résultat, ou trop de recherches en cours. Attendez la fin de vos recherches, ou réessayez plus tard avec un métier plus courant ou tout le pays.");