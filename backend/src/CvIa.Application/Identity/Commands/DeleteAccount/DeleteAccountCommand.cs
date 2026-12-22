using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.DeleteAccount;

/// <summary>UC-010 : le compte connecté confirme sa suppression avec le code reçu sur son numéro.</summary>
/// <param name="UserId">Le compte connecté.</param>
/// <param name="Code">Les 6 chiffres reçus.</param>
/// <param name="DeviceId">Appareil lu dans le cookie <c>cvia_device</c> ; <c>null</c> s'il n'en a pas.</param>
public sealed record DeleteAccountCommand(Guid UserId, string Code, Guid? DeviceId) : ICommand<DeleteAccountResponse>
{
    public override string ToString() => nameof(DeleteAccountCommand);
}