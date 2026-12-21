namespace CvIa.Application.Billing.Commands.SettlePayment;

/// <summary><paramref name="IsSettled"/> est faux si le paiement avait déjà sa fin (UC-023 R10).</summary>
public sealed record SettlePaymentResponse(Guid PaymentId, bool IsSettled);