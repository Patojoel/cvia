using CvIa.Domain.Billing;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>Les valeurs écrites en base et renvoyées au front : un contrat, elles ne se renomment pas.</summary>
internal static class BillingCodes
{
    public const string WelcomeBonus = "welcome_bonus";
    public const string ReferralBonus = "referral_bonus";
    public const string Purchase = "purchase";
    public const string Expiry = "expiry";
    public const string Debit = "debit";
    public const string Refund = "refund";
    public const string Adjustment = "adjustment";

    public const string Debited = "debited";
    public const string Refunded = "refunded";

    public static string Kind(CreditEntryKind kind) => kind switch
    {
        CreditEntryKind.WelcomeBonus => WelcomeBonus,
        CreditEntryKind.ReferralBonus => ReferralBonus,
        CreditEntryKind.Purchase => Purchase,
        CreditEntryKind.Expiry => Expiry,
        CreditEntryKind.Debit => Debit,
        CreditEntryKind.Refund => Refund,
        CreditEntryKind.Adjustment => Adjustment,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    public static CreditEntryKind Kind(string code) => Enum.GetValues<CreditEntryKind>().Single(kind => Kind(kind) == code);

    public static string Outcome(CreditReservationOutcome outcome) => outcome switch
    {
        CreditReservationOutcome.Debited => Debited,
        CreditReservationOutcome.Refunded => Refunded,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
    };
}