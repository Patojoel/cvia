using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioProjectLimit()
    : BusinessRuleViolation("PORTFOLIO_PROJECT_LIMIT", "Un portfolio contient 12 projets au plus.");