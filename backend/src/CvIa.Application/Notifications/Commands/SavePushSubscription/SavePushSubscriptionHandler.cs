using CvIa.Application.Shared;
using CvIa.Domain.Notifications;

namespace CvIa.Application.Notifications.Commands.SavePushSubscription;

public sealed class SavePushSubscriptionHandler(IPushSubscriptionRepository subscriptions, TimeProvider clock)
    : ICommandHandler<SavePushSubscriptionCommand, SavePushSubscriptionResponse>
{
    public async Task<SavePushSubscriptionResponse> Handle(SavePushSubscriptionCommand command, CancellationToken cancellationToken)
    {
        var subscription = PushSubscription.Create(command.SubscriptionId, command.UserId, command.Endpoint, clock.GetUtcNow());
        var others = (await subscriptions.ListOfOwner(command.UserId, cancellationToken)).Where(s => s.Endpoint != subscription.Endpoint).ToList();
        foreach (var oldest in others.Take(others.Count - PushSubscription.MaxDevices + 1))
        {
            await subscriptions.Delete(command.UserId, oldest.Id, cancellationToken);
        }

        await subscriptions.Save(subscription, cancellationToken);
        return new SavePushSubscriptionResponse(subscription.Id);
    }
}