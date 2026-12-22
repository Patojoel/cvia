namespace CvIa.Domain.Billing.Payments;

/// <summary>Un paiement relu en base : l'objet, son intention, son encaissement, son lancement s'il a eu lieu, et sa fin, s'il en a une.</summary>
public sealed record PaymentSnapshot(
    Guid Id,
    Guid StateId,
    Guid UserId,
    PaymentPack Pack,
    PaymentMethod Method,
    string Provider,
    string IdempotencyKey,
    string? ProviderRef,
    DateTimeOffset RequestedAt,
    PaymentSettlement? Settlement,
    int Version);