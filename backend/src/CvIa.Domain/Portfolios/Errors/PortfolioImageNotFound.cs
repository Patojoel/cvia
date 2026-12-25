using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioImageNotFound()
    : NotFoundError("PORTFOLIO_IMAGE_NOT_FOUND", "Cette image n'existe pas.");