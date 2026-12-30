using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioPaletteUnknown()
    : BusinessRuleViolation("PORTFOLIO_PALETTE_UNKNOWN", "Cette couleur de site n'existe pas.");