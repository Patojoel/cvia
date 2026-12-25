using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioImageLimit()
    : BusinessRuleViolation("PORTFOLIO_IMAGE_LIMIT", "Un projet a 5 images au plus.");