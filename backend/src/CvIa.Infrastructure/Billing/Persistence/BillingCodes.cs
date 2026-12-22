using CvIa.Domain.Billing;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>Les valeurs écrites en base et renvoyées au front : un contrat, elles ne se renomment pas.</summary>
internal static class BillingCodes
{
    public const string WelcomeBonus = "welcome_bonus";
    public const string Purchase = "purchase";
    public const string Expiry = "expiry";
    public const string Debit = "debit";
    public const string Refund = "refund";

    public const string Debited = "debited";
    public const string Refunded = "refunded";

    public static string Kind(CreditEntryKind kind) => kind switch
    {
        CreditEntryKind.WelcomeBonus => WelcomeBonus,
        CreditEntryKind.Purchase => Purchase,
        CreditEntryKind.Expiry => Expiry,
        CreditEntryKind.Debit => Debit,
        CreditEntryKind.Refund => Refund,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public static string Outcome(CreditReservationOutcome outcome) => outcome switch
    {
        CreditReservationOutcome.Debited => Debited,
        CreditReservationOutcome.Refunded => Refunded,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
    };
}