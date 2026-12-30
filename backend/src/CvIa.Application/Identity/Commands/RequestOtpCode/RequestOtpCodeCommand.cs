using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.RequestOtpCode;

/// <summary>Demande d'un code OTP par un visiteur non connecté.</summary>
/// <param name="CountryCode">Code ISO du pays choisi.</param>
/// <param name="NationalNumber">Numéro sans indicatif.</param>
/// <param name="Channel">Canal d'envoi demandé.</param>
/// <param name="Language">Langue du message.</param>
/// <param name="TermsVersion">Version des conditions acceptées, ou <c>null</c>.</param>
/// <param name="DeviceId">Appareil lu dans le cookie <c>cvia_device</c> ; <c>null</c> si le visiteur n'en a pas encore.</param>
public sealed record RequestOtpCodeCommand(
    string CountryCode,
    string NationalNumber,
    OtpChannel Channel,
    UiLanguage Language,
    string? TermsVersion,
    Guid? DeviceId) : ICommand<RequestOtpCodeResponse>, ICommandInSteps
{
    // Le numéro est une donnée personnelle : il ne sort pas dans un journal.
    public override string ToString() => nameof(RequestOtpCodeCommand);
}