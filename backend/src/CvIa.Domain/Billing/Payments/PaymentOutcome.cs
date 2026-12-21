namespace CvIa.Domain.Billing.Payments;

/// <summary>La réponse d'un fournisseur sur un encaissement : confirmé (avec le montant encaissé) ou refusé.</summary>
public sealed record PaymentOutcome(bool IsConfirmed, long AmountMinor, string Currency)
{
    public static PaymentOutcome Refused { get; } = new(false, 0, "");

    public static PaymentOutcome Confirmed(long amountMinor, string currency) => new(true, amountMinor, currency);
}