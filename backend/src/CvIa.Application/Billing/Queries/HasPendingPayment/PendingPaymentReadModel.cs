namespace CvIa.Application.Billing.Queries.HasPendingPayment;

/// <summary>Vrai si un paiement du compte attend encore la réponse du fournisseur.</summary>
public sealed record PendingPaymentReadModel(bool HasPendingPayment);