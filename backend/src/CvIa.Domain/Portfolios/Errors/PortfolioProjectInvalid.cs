using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioProjectInvalid()
    : BusinessRuleViolation("PORTFOLIO_PROJECT_INVALID", "Un projet a un titre, un rôle et une description plus courts.");