using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.RequestAccountDeletionCode;

/// <summary>UC-010 : le compte connecté demande le code qui confirmera la suppression, envoyé sur son propre numéro.</summary>
/// <param name="UserId">Le compte connecté.</param>
/// <param name="Channel">Canal d'envoi demandé.</param>
/// <param name="DeviceId">Appareil lu dans le cookie <c>cvia_device</c> ; <c>null</c> s'il n'en a pas encore.</param>
public sealed record RequestAccountDeletionCodeCommand(Guid UserId, OtpChannel Channel, Guid? DeviceId) : ICommand<RequestAccountDeletionCodeResponse>, ICommandInSteps;