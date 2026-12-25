using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Notifications.Commands.DeletePushSubscription;
using CvIa.Application.Notifications.Commands.SavePushSubscription;
using CvIa.Application.Notifications.Commands.SetDeadlineReminders;
using CvIa.Application.Notifications.Queries.GetMyNotifications;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Notifications;

/// <summary>UC-103 et UC-104 : comment le compte est prévenu.</summary>
public static class NotificationsEndpoints
{
    public static IEndpointRouteBuilder MapNotifications(this IEndpointRouteBuilder api)
    {
        var mine = api.MapGroup("/me").WithTags("Notifications").RequireAuthorization();

        mine.MapGet("/notifications", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyNotificationsQuery(user.UserId), ct))
            .WithName("GetMyNotifications")
            .WithSummary("Lire comment on est prévenu, et les offres à envoyer d'ici 2 jours")
            .Produces<NotificationsReadModel>();

        mine.MapPut("/notifications", async Task<NoContent> (
                    SetDeadlineRemindersRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new SetDeadlineRemindersCommand(user.UserId, body.RemindsDeadlines), ct);
                    return TypedResults.NoContent();
                })
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("SetDeadlineReminders")
            .WithSummary("Recevoir ou couper les rappels de date limite")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        mine.MapPut("/push-subscriptions/{subscriptionId:guid}", async Task<NoContent> (
                    Guid subscriptionId, SavePushSubscriptionRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new SavePushSubscriptionCommand(user.UserId, subscriptionId, body.Endpoint), ct);
                    return TypedResults.NoContent();
                })
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("SavePushSubscription")
            .WithSummary("Prévenir ce navigateur (5 appareils au plus, le plus ancien est oublié)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        mine.MapDelete("/push-subscriptions/{subscriptionId:guid}", async Task<NoContent> (
                    Guid subscriptionId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new DeletePushSubscriptionCommand(user.UserId, subscriptionId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("DeletePushSubscription")
            .WithSummary("Ne plus prévenir ce navigateur");

        return api;
    }
}