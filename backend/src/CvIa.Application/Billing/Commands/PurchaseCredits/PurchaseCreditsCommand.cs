using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.PurchaseCredits;

public sealed record PurchaseCreditsCommand(Guid UserId, Guid PaymentId, int Credits)
    : ICommand<PurchaseCreditsResponse>, IRetriedOnConcurrencyConflict;