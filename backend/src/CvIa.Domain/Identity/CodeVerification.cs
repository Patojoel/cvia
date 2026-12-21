namespace CvIa.Domain.Identity;

/// <summary>Une saisie du code : l'intention (<paramref name="StateId"/>) et son issue, sur l'appareil qui l'a faite.</summary>
public sealed record CodeVerification(Guid StateId, DateTimeOffset At, DeviceId Device, VerificationOutcome Outcome);