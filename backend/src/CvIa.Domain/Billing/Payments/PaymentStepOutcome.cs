namespace CvIa.Domain.Billing.Payments;

public enum PaymentStepOutcome
{
    Confirmed,
    Rejected,
}

/// <summary>La fin du paiement : une seule, écrite une fois (UC-023 R10). <paramref name="CompletedBy"/> dit qui l'a apportée.</summary>
public sealed record PaymentSettlement(PaymentStepOutcome Outcome, string CompletedBy, DateTimeOffset CompletedAt);