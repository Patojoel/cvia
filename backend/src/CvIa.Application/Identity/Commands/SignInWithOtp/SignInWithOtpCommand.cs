using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.SignInWithOtp;

/// <summary>Vérification du code reçu : connecte le visiteur, et crée son compte la première fois.</summary>
/// <param name="PhoneNumber">Numéro complet au format E.164.</param>
/// <param name="Code">Le code à six chiffres saisi.</param>
/// <param name="ReferralCode">Code de parrainage, pris en compte à la création du compte seulement.</param>
/// <param name="DeviceId">Appareil du cookie <c>cvia_device</c>, ou <c>null</c>.</param>
public sealed record SignInWithOtpCommand(string PhoneNumber, string Code, string? ReferralCode, Guid? DeviceId)
    : ICommand<SignInWithOtpResponse>
{
    public override string ToString() => nameof(SignInWithOtpCommand);
}