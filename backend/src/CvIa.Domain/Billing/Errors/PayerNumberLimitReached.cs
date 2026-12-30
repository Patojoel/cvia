using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R15 : le téléphone qui paie a déjà été sollicité cinq fois en une heure, par ce compte ou par d'autres.</summary>
public sealed class PayerNumberLimitReached(int retryAfterSeconds) : TooManyRequestsError(
    "PAYER_NUMBER_LIMIT_REACHED",
    "Ce numéro a déjà reçu 5 demandes de paiement en une heure. Réessaie plus tard ou paie avec un autre numéro.",
    retryAfterSeconds);