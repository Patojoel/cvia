using CvIa.Application.Admin.Commands.RecordAdminAction;
using CvIa.Application.Shared;
using CvIa.Domain.Shared;

namespace CvIa.Application.Admin.Subscribers;

/// <summary>UC-073, RC3 : toute action d'administration est inscrite au journal dans sa transaction.</summary>
public sealed class WhenAdministrativeActionTaken(ICommandDispatcher commands) : IDomainEventSubscriber<IAdministrativeAction>
{
    public Task Handle(IAdministrativeAction domainEvent, CancellationToken cancellationToken) =>
        commands.Send(
            new RecordAdminActionCommand(
                domainEvent.ActorId,
                domainEvent.Action,
                domainEvent.TargetId,
                domainEvent.Changes,
                domainEvent.Reason,
                domainEvent.OccurredAt),
            cancellationToken);
}