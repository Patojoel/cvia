namespace CvIa.Application.Billing.Queries.GetMyPayment;

/// <summary>Un paiement du compte, avec son statut déduit (UC-023).</summary>
/// <param name="Id">Identifiant du paiement.</param>
/// <param name="Status">pending, expired, confirmed ou failed.</param>
/// <param name="Method">Moyen de paiement : mtn_momo ou orange_money.</param>
/// <param name="Credits">Crédits du pack payé.</param>
/// <param name="AmountMinor">Prix figé, dans la plus petite unité de la devise.</param>
/// <param name="Currency">Devise ISO 4217.</param>
/// <param name="RequestedAt">Heure de la demande.</param>
/// <param name="ExpiresAt">Fin de l'attente (10 min après la demande).</param>
public sealed record PaymentReadModel(
    Guid Id,
    string Status,
    string Method,
    int Credits,
    long AmountMinor,
    string Currency,
    DateTimeOffset RequestedAt,
    DateTimeOffset ExpiresAt);