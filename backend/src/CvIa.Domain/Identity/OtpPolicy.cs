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
    TimeSpan VerificationReplay,
    int DailyBudgetPerCountry,
    int MaxCodesPerNumberPerDay)
{
    /// <summary>La période du budget d'un pays et du plafond quotidien d'un numéro (UC-111).</summary>
    public static readonly TimeSpan Day = TimeSpan.FromHours(24);

    /// <summary>UC-111 : au-delà, un téléphone qui avait confirmé son numéro redevient un inconnu.</summary>
    public static readonly TimeSpan ConfirmationValidity = TimeSpan.FromDays(90);

    /// <summary>
    /// UC-111 R7 : les téléphones connus d'un numéro, les derniers à l'avoir confirmé. Quelqu'un qui a eu la carte SIM en main ne garde
    /// donc pas une réserve de téléphones pour envoyer des codes à son titulaire : une nouvelle confirmation chasse la plus ancienne.
    /// </summary>
    public const int KnownPhonesPerNumber = 3;

    /// <summary>UC-111 R7 : le plafond du jour propre à un téléphone confirmé.</summary>
    public const int MaxCodesPerConfirmedPhonePerDay = 10;

    /// <summary>UC-111 R4 : les codes d'un numéro sur 24 heures qui peuvent puiser dans la réserve du budget.</summary>
    public const int PriorityCodesPerNumberPerDay = 5;

    /// <summary>Jusqu'où remonter pour juger une demande : la fenêtre des plafonds ou le jour, le plus long.</summary>
    public TimeSpan HistoryDepth => Window > Day ? Window : Day;
}