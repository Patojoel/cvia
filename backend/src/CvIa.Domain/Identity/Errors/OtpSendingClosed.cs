using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-111 R9 : l'envoi des codes est fermé par la configuration. Réessayer n'y change rien.</summary>
public sealed class OtpSendingClosed()
    : ServiceUnavailableError("OTP_SENDING_CLOSED", "L'envoi de codes n'est pas encore ouvert. La connexion avec Google fonctionne.");