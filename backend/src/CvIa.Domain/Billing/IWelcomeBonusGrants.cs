namespace CvIa.Domain.Billing;

/// <summary>
/// Les empreintes de numéros déjà créditées (UC-020 R1) : une fois par numéro, pour toujours, même après la suppression du compte.
/// La base tranche une course (clé primaire sur l'empreinte).
/// </summary>
public interface IWelcomeBonusGrants
{
    Task<bool> HasBeenGranted(byte[] phoneNumberFingerprint, CancellationToken cancellationToken);

    Task Add(byte[] phoneNumberFingerprint, DateTimeOffset grantedAt, CancellationToken cancellationToken);
}