namespace CvIa.Api.Identity.Responses;

/// <summary>Le code est parti. Durées relatives, sans identifiant ni indice sur l'existence d'un compte.</summary>
/// <param name="Channel">Canal utilisé : sms ou whatsapp.</param>
/// <param name="ExpiresInSeconds">Validité du code, en secondes.</param>
/// <param name="ResendAfterSeconds">Délai avant de pouvoir en demander un autre, en secondes.</param>
public sealed record RequestOtpCodeBody(string Channel, int ExpiresInSeconds, int ResendAfterSeconds);