using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioNotFound()
    : NotFoundError("PORTFOLIO_NOT_FOUND", "Tu n'as pas encore de portfolio.");