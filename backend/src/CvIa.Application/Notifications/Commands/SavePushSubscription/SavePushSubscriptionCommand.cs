using CvIa.Application.Shared;

namespace CvIa.Application.Notifications.Commands.SavePushSubscription;

/// <summary>Prévenir ce navigateur. L'id vient du front.</summary>
public sealed record SavePushSubscriptionCommand(Guid UserId, Guid SubscriptionId, string Endpoint) : ICommand<SavePushSubscriptionResponse>
{
    /// <summary>L'adresse est un secret : elle ne s'écrit dans aucun log.</summary>
    public override string ToString() => $"{nameof(SavePushSubscriptionCommand)} {SubscriptionId}";
}