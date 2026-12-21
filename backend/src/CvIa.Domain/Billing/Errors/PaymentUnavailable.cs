using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R14 : le fournisseur de paiement ne répond pas, ou aucun n'est branché pour ce moyen de paiement.</summary>
public sealed class PaymentUnavailable() : ServiceUnavailableError("PAYMENT_UNAVAILABLE", "Le paiement est momentanément indisponible. Réessayez dans un instant.");