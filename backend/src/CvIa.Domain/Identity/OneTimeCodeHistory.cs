namespace CvIa.Domain.Identity;

/// <summary>Un code déjà envoyé à un numéro, avec les dates de ses vérifications rejetées.</summary>
public sealed record SentCode(DateTimeOffset SentAt, IReadOnlyList<DateTimeOffset> RejectedAt, DeviceId? Device = null);

/// <summary>
/// Ce que <see cref="OneTimeCodeIssuance"/> doit voir : les codes du numéro (au moins ceux de la fenêtre,
/// et le dernier même plus ancien) et les envois de l'appareil. Chargé sous le verrou du numéro.
/// </summary>
public sealed record OneTimeCodeHistory(IReadOnlyList<SentCode> OfNumber, IReadOnlyList<DateTimeOffset> SentToDevice)
{
    public static OneTimeCodeHistory Empty { get; } = new([], []);
}