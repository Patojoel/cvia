namespace CvIa.Domain.Identity;

/// <summary>Un code déjà envoyé à un numéro, avec les dates de ses vérifications rejetées.</summary>
public sealed record SentCode(DateTimeOffset SentAt, IReadOnlyList<DateTimeOffset> RejectedAt, DeviceId? Device = null);

/// <summary>Un appareil qui a saisi un bon code envoyé à ce numéro, et la date de la dernière fois.</summary>
public sealed record DeviceConfirmation(DeviceId Device, DateTimeOffset At);

/// <summary>
/// Ce que <see cref="OneTimeCodeIssuance"/> doit voir : les codes du numéro (au moins ceux de la fenêtre,
/// et le dernier même plus ancien) et les envois de l'appareil. Chargé sous le verrou du numéro.
/// </summary>
public sealed record OneTimeCodeHistory(
    IReadOnlyList<SentCode> OfNumber, IReadOnlyList<DateTimeOffset> SentToDevice, IReadOnlyList<DeviceConfirmation>? ConfirmedDevices = null)
{
    /// <summary>Cet appareil est un des trois derniers à avoir saisi un bon code envoyé à ce numéro, il y a moins de 90 jours (UC-111).</summary>
    public bool IsConfirmed(DeviceId device, DateTimeOffset now) =>
        ConfirmedDevices?
            .OrderByDescending(c => c.At)
            .Take(OtpPolicy.KnownPhonesPerNumber)
            .Any(c => c.Device == device && c.At > now - OtpPolicy.ConfirmationValidity) == true;

    /// <summary>
    /// UC-111 R4 : la priorité sur le budget ne vaut que pour les premiers codes du numéro sur 24 heures, sinon un seul numéro
    /// suffirait à consommer la réserve.
    /// </summary>
    public bool HasPriorityLeft(DateTimeOffset now) =>
        OfNumber.Count(code => code.SentAt > now - OtpPolicy.Day) < OtpPolicy.PriorityCodesPerNumberPerDay;

    public static OneTimeCodeHistory Empty { get; } = new([], []);
}