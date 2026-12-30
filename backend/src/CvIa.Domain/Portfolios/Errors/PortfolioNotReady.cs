using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioNotReady()
    : ConflictError("PORTFOLIO_NOT_READY", "Il faut un CV global et au moins un projet pour mettre son site en ligne.");