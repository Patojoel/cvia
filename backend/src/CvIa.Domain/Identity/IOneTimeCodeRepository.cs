namespace CvIa.Domain.Identity;

/// <summary>
/// Exception documentée à « toute méthode prend le userId » : un code précède l'existence du compte,
/// il se retrouve par l'empreinte du numéro et par l'appareil.
/// </summary>
public interface IOneTimeCodeRepository
{
    /// <summary>
    /// Pose le verrou du numéro (jusqu'à la fin de la transaction : un double appui n'envoie qu'un code),
    /// puis charge l'historique : les codes du numéro depuis <paramref name="since"/> plus le dernier, les envois de l'appareil
    /// et les appareils qui ont déjà saisi un bon code envoyé à ce numéro.
    /// </summary>
    Task<OneTimeCodeHistory> LockAndLoadHistory(
        PhoneNumberFingerprint phoneFingerprint, DeviceId device, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>
    /// Parmi les codes envoyés pour ce pays depuis <paramref name="since"/>, la date du <paramref name="rank"/>-ième plus récent ;
    /// <c>null</c> s'il y en a moins.
    /// </summary>
    Task<DateTimeOffset?> FindNthLatestSend(string countryCode, DateTimeOffset since, int rank, CancellationToken cancellationToken);

    /// <summary>
    /// Pose le même verrou du numéro, puis charge son dernier code avec ses vérifications ; <c>null</c> si le numéro n'a jamais demandé de code.
    /// Deux vérifications simultanées passent donc l'une après l'autre.
    /// </summary>
    Task<OneTimeCode?> LockAndLoadLatest(PhoneNumberFingerprint phoneFingerprint, CancellationToken cancellationToken);

    /// <summary>
    /// Pose le même verrou, puis efface un code jamais parti. Il reste si quelqu'un a déjà essayé un code : les essais et le blocage
    /// ne s'effacent pas. Sans effet s'il n'existe pas.
    /// </summary>
    Task Withdraw(Guid codeId, CancellationToken cancellationToken);

    /// <summary>Insère un code nouveau, ou les vérifications ajoutées à un code existant (jamais de mise à jour du code).</summary>
    Task Save(OneTimeCode code, CancellationToken cancellationToken);
}