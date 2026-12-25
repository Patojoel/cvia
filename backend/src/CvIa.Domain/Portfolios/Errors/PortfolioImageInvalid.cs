using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioImageInvalid()
    : BusinessRuleViolation("PORTFOLIO_IMAGE_INVALID", "Envoie une image JPEG, PNG ou WebP de 2 Mo au plus.");