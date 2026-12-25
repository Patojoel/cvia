using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioLinkInvalid()
    : BusinessRuleViolation("PORTFOLIO_LINK_INVALID", "Un lien de projet commence par https:// et mène à un site.");