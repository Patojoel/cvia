using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Portfolios.Errors;

public sealed class PortfolioAddressTaken()
    : ConflictError("PORTFOLIO_ADDRESS_TAKEN", "Cette adresse est déjà prise.");