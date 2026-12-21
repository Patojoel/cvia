namespace CvIa.Application.Identity.Commands.RequestPhoneNumberCode;

/// <summary>Résultat de la demande. L'appareil sert à poser le cookie et ne sort jamais dans le corps HTTP.</summary>
public sealed record RequestPhoneNumberCodeResponse(
    string Channel,
    int ExpiresInSeconds,
    int ResendAfterSeconds,
    Guid DeviceId,
    bool DeviceIsNew);