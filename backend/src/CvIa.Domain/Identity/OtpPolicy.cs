namespace CvIa.Domain.Identity;

/// <summary>Les durées et plafonds du code OTP (UC-002, UC-003), lus dans la configuration par l'infrastructure.</summary>
public sealed record OtpPolicy(
    TimeSpan CodeLifetime,
    TimeSpan ResendDelay,
    TimeSpan Window,
    int MaxCodesPerNumber,
    int MaxCodesPerNumberAndDevice,
    int MaxCodesPerDevice,
    int MaxAttempts,
    TimeSpan Lockout,
    TimeSpan VerificationReplay);