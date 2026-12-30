using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.RequestPhoneNumberCode;

/// <summary>UC-012 : un compte sans numéro demande le code qui prouvera son numéro. Ni langue (celle du compte), ni conditions.</summary>
/// <param name="UserId">Le compte connecté.</param>
/// <param name="CountryCode">Code ISO du pays de l'indicatif.</param>
/// <param name="NationalNumber">Numéro sans indicatif.</param>
/// <param name="Channel">Canal d'envoi demandé.</param>
/// <param name="DeviceId">Appareil lu dans le cookie <c>cvia_device</c> ; <c>null</c> s'il n'en a pas encore.</param>
public sealed record RequestPhoneNumberCodeCommand(
    Guid UserId,
    string CountryCode,
    string NationalNumber,
    OtpChannel Channel,
    Guid? DeviceId) : ICommand<RequestPhoneNumberCodeResponse>, ICommandInSteps
{
    // Le numéro est une donnée personnelle : il ne sort pas dans un journal.
    public override string ToString() => nameof(RequestPhoneNumberCodeCommand);
}