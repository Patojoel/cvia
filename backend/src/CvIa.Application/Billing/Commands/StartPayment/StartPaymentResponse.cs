namespace CvIa.Application.Billing.Commands.StartPayment;

/// <summary>Le paiement lancé : le prix et les crédits figés (UC-023 R3). Le statut se lit par <c>GET /me/payments/{id}</c>.</summary>
/// <param name="PaymentId">Identifiant du paiement, généré par le serveur.</param>
/// <param name="Method">Moyen de paiement : mtn_momo ou orange_money.</param>
/// <param name="Credits">Crédits du pack, ajoutés à la confirmation.</param>
/// <param name="AmountMinor">Prix figé, dans la plus petite unité de la devise.</param>
/// <param name="Currency">Devise ISO 4217 (ex. XAF).</param>
/// <param name="RequestedAt">Heure de la demande.</param>
/// <param name="ExpiresAt">Au-delà, sans réponse, le paiement est « expiré » pour le candidat (10 min).</param>
public sealed record StartPaymentResponse(
    Guid PaymentId,
    string Method,
    int Credits,
    long AmountMinor,
    string Currency,
    DateTimeOffset RequestedAt,
    DateTimeOffset ExpiresAt);