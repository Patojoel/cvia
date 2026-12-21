using CvIa.Domain.Billing;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>Les valeurs écrites en base et renvoyées au front : un contrat, elles ne se renomment pas.</summary>
internal static class BillingCodes
{
    public const string WelcomeBonus = "welcome_bonus";

    public static string Kind(CreditEntryKind kind) => kind switch
    {
        CreditEntryKind.WelcomeBonus => WelcomeBonus,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}