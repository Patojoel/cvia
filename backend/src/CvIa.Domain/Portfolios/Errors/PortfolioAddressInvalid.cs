using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioAddressInvalid()
    : BusinessRuleViolation("PORTFOLIO_ADDRESS_INVALID", "Une adresse a 3 à 40 lettres sans accent, chiffres ou tirets.");