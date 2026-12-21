using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class CountryNotAvailable()
    : BusinessRuleViolation("COUNTRY_NOT_AVAILABLE", "Le service n'est pas encore ouvert dans ce pays.");