using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-007b R4 : un changement de pays au plus tous les 30 jours.</summary>
public sealed class CountryChangeTooSoon() : BusinessRuleViolation("COUNTRY_CHANGE_TOO_SOON", "Vous avez changé de pays il y a moins de 30 jours.");