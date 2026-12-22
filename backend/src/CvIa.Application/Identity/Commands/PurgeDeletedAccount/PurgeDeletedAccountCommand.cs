using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.PurgeDeletedAccount;

/// <summary>UC-011 : effacer un compte dont la suppression a été demandée il y a 30 jours. Envoyée par la tâche du système.</summary>
public sealed record PurgeDeletedAccountCommand(Guid UserId) : ICommand<PurgeDeletedAccountResponse>;