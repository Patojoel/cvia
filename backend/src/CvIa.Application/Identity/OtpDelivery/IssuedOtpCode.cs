using CvIa.Application.Identity.Ports;

namespace CvIa.Application.Identity.OtpDelivery;

/// <summary>Un code écrit et validé, pas encore envoyé. <see cref="Message"/> porte le code en clair : il ne sort pas de la mémoire.</summary>
public sealed record IssuedOtpCode(
    Guid CodeId, OtpMessage Message, int ExpiresInSeconds, int ResendAfterSeconds, Guid DeviceId, bool DeviceIsNew);