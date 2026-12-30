using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioSiteNotFound()
    : NotFoundError("PORTFOLIO_SITE_NOT_FOUND", "Ce site n'existe pas ou n'est plus en ligne.");