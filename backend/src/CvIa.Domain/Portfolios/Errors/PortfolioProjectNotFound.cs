using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioProjectNotFound()
    : NotFoundError("PORTFOLIO_PROJECT_NOT_FOUND", "Ce projet n'existe pas.");