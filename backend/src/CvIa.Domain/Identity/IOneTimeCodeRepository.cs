namespace CvIa.Domain.Identity;

/// <summary>
/// Exception documentée à « toute méthode prend le userId » : un code précède l'existence du compte,
/// il se retrouve par l'empreinte du numéro et par l'appareil.
/// </summary>
public interface IOneTimeCodeRepository
{
    /// <summary>
    /// Pose le verrou du numéro (jusqu'à la fin de la transaction : un double appui n'envoie qu'un code),
    /// puis charge l'historique : les codes du numéro depuis <paramref name="since"/> plus le dernier, et les envois de l'appareil.
    /// </summary>
    Task<OneTimeCodeHistory> LockAndLoadHistory(
        PhoneNumberFingerprint phoneFingerprint, DeviceId device, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>
    /// Pose le même verrou du numéro, puis charge son dernier code avec ses vérifications ; <c>null</c> si le numéro n'a jamais demandé de code.
    /// Deux vérifications simultanées passent donc l'une après l'autre.
    /// </summary>
    Task<OneTimeCode?> LockAndLoadLatest(PhoneNumberFingerprint phoneFingerprint, CancellationToken cancellationToken);

    /// <summary>Insère un code nouveau, ou les vérifications ajoutées à un code existant (jamais de mise à jour du code).</summary>
    Task Save(OneTimeCode code, CancellationToken cancellationToken);
}