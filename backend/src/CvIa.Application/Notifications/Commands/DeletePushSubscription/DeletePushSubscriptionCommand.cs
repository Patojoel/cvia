using CvIa.Application.Shared;

namespace CvIa.Application.Notifications.Commands.DeletePushSubscription;

/// <summary>Ne plus prévenir ce navigateur : le candidat l'a demandé, ou son adresse ne répond plus.</summary>
public sealed record DeletePushSubscriptionCommand(Guid UserId, Guid SubscriptionId) : ICommand<DeletePushSubscriptionResponse>;