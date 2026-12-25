using CvIa.Application.Shared;
using CvIa.Domain.Notifications;

namespace CvIa.Application.Notifications.Commands.DeletePushSubscription;

public sealed class DeletePushSubscriptionHandler(IPushSubscriptionRepository subscriptions)
    : ICommandHandler<DeletePushSubscriptionCommand, DeletePushSubscriptionResponse>
{
    public async Task<DeletePushSubscriptionResponse> Handle(DeletePushSubscriptionCommand command, CancellationToken cancellationToken)
    {
        await subscriptions.Delete(command.UserId, command.SubscriptionId, cancellationToken);
        return new DeletePushSubscriptionResponse(command.SubscriptionId);
    }
}