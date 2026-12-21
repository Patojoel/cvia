using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.AddPhoneNumber;

/// <summary>UC-012 : le compte connecté saisit le code d'ajout reçu sur son numéro.</summary>
/// <param name="UserId">Le compte connecté.</param>
/// <param name="PhoneNumber">Numéro au format E.164, celui de la demande.</param>
/// <param name="Code">Les 6 chiffres reçus.</param>
/// <param name="DeviceId">Appareil lu dans le cookie <c>cvia_device</c> ; <c>null</c> s'il n'en a pas.</param>
public sealed record AddPhoneNumberCommand(Guid UserId, string PhoneNumber, string Code, Guid? DeviceId)
    : ICommand<AddPhoneNumberResponse>;