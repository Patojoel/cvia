namespace CvIa.Application.Identity.Commands.RequestAccountDeletionCode;

/// <summary>Résultat de la demande. L'appareil sert à poser le cookie et ne sort jamais dans le corps HTTP.</summary>
public sealed record RequestAccountDeletionCodeResponse(string Channel, int ExpiresInSeconds, int ResendAfterSeconds, Guid DeviceId, bool DeviceIsNew);