using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class OtpDeliveryFailed()
    : ServiceUnavailableError("OTP_DELIVERY_FAILED", "Le code n'a pas pu être envoyé. Réessaie dans un instant.");