using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioSectionUnknown()
    : BusinessRuleViolation("PORTFOLIO_SECTION_UNKNOWN", "Cette rubrique ne peut pas être cachée.");