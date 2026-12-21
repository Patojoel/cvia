namespace CvIa.Application.Billing.Commands.PurchaseCredits;

public sealed record PurchaseCreditsResponse(Guid UserId, int Credits);