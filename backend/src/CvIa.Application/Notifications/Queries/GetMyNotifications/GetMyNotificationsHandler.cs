using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Notifications.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Notifications;

namespace CvIa.Application.Notifications.Queries.GetMyNotifications;

public sealed class GetMyNotificationsHandler(
    INoticePush push, IPushSubscriptionRepository subscriptions, IDeadlineReminders reminders, IDeadlineOffersReader deadlines, IQueryDispatcher queries,
    TimeProvider clock)
    : IQueryHandler<GetMyNotificationsQuery, NotificationsReadModel>
{
    public async Task<NotificationsReadModel> Handle(GetMyNotificationsQuery query, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        return new NotificationsReadModel(
            push.PublicKey,
            (await subscriptions.ListOfOwner(query.UserId, cancellationToken)).Count > 0,
            me.EmailVerified,
            await reminders.AreOn(query.UserId, cancellationToken),
            await deadlines.Between(query.UserId, today, today.AddDays(DailyNotice.DaysBeforeDeadline), cancellationToken));
    }
}