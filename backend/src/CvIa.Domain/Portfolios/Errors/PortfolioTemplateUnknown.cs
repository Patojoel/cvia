using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioTemplateUnknown()
    : BusinessRuleViolation("PORTFOLIO_TEMPLATE_UNKNOWN", "Ce modèle de portfolio n'existe pas.");