using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>L'e-mail de confirmation n'a pas pu partir (UC-008) : rien n'est enregistré.</summary>
public sealed class EmailDeliveryFailed()
    : ServiceUnavailableError("EMAIL_DELIVERY_FAILED", "L'e-mail n'a pas pu être envoyé. Réessaie dans un instant.");