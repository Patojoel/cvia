using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands;

/// <summary>Ce qui peut encore redevenir offert quand des crédits reviennent (UC-025 R5, UC-112 R2).</summary>
internal static class OfferedCredits
{
    /// <summary>Les crédits des lots offerts encore valides à <paramref name="now"/>.</summary>
    public static async Task<int> OfferedCapacity(
        this ICreditAccountRepository accounts, Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        (await accounts.OpenOfferedLots(userId, cancellationToken)).Where(lot => lot.ExpiresAt > now).Sum(lot => lot.Amount);
}