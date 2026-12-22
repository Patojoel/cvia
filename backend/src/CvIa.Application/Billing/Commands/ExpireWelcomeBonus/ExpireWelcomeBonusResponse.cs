namespace CvIa.Application.Billing.Commands.ExpireWelcomeBonus;

/// <summary><paramref name="IsProcessed"/> est faux si le lot était déjà traité, ou pas encore échu.</summary>
public sealed record ExpireWelcomeBonusResponse(Guid LotId, bool IsProcessed, int ExpiredCredits);