using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobAlerts;
using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.Notifications.Commands.DeletePushSubscription;
using CvIa.Application.Notifications.Commands.RecordDailyNotice;
using CvIa.Application.Notifications.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Notifications;

namespace CvIa.Application.Notifications;

/// <summary>Par où le compte a été prévenu ; <see cref="None"/> : rien à dire, ou aucun moyen (tout reste visible dans l'application).</summary>
public enum NoticeChannel
{
    None,
    Push,
    Email,
}

/// <summary>
/// UC-103 et UC-104 : le tour du jour d'un compte. Cherche ses nouvelles offres et ses dates limites, puis le prévient une seule fois, sur ses
/// appareils ou sinon par e-mail.
/// </summary>
public sealed class DailyNoticeSender(
    AlertOfferFinder finder,
    IMyJobAlertsReader alerts,
    IDeadlineOffersReader deadlines,
    IDeadlineReminders reminders,
    IDailyNoticeRepository notices,
    IPushSubscriptionRepository subscriptions,
    INoticePush push,
    INoticeMailer mailer,
    INoticeLinks links,
    IQueryDispatcher queries,
    ICommandDispatcher commands,
    TimeProvider clock)
{
    public async Task<NoticeChannel> Run(Guid userId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        if (await notices.Exists(userId, today, cancellationToken))
        {
            return NoticeChannel.None;
        }

        await finder.Run(userId, cancellationToken);
        // Le tri peut durer : si la suppression du compte a été demandée pendant ce temps, aucun message ne part.
        // Les offres que ce tri vient de garder s'effacent avec le compte.
        var account = await queries.Send(new GetAccountAccessQuery(userId), cancellationToken);
        if (!account.IsOpen)
        {
            return NoticeChannel.None;
        }

        // Depuis minuit, pas depuis le début de ce tour : un tour coupé avant l'envoi a déjà gardé ses offres.
        var offers = await alerts.Offers(userId, new DateTimeOffset(today, TimeOnly.MinValue, TimeSpan.Zero), cancellationToken);
        var due = await reminders.AreOn(userId, cancellationToken) ? await Due(userId, today, cancellationToken) : [];
        var recorded = await commands.Send(new RecordDailyNoticeCommand(userId, today, offers.Count, due.Count), cancellationToken);
        if (!recorded.SaysSomething)
        {
            return NoticeChannel.None;
        }

        return await Push(userId, cancellationToken) ? NoticeChannel.Push : await Email(userId, offers, due, cancellationToken);
    }

    private Task<IReadOnlyList<DeadlineOffer>> Due(Guid userId, DateOnly today, CancellationToken cancellationToken)
    {
        var day = today.AddDays(DailyNotice.DaysBeforeDeadline);
        return deadlines.Between(userId, day, day, cancellationToken);
    }

    private async Task<bool> Push(Guid userId, CancellationToken cancellationToken)
    {
        if (push.PublicKey is null)
        {
            return false;
        }

        var isSent = false;
        foreach (var subscription in await subscriptions.ListOfOwner(userId, cancellationToken))
        {
            var delivery = await push.Send(subscription.Endpoint, cancellationToken);
            isSent |= delivery == PushDelivery.Sent;
            if (delivery == PushDelivery.Gone)
            {
                await commands.Send(new DeletePushSubscriptionCommand(userId, subscription.Id), cancellationToken);
            }
        }

        return isSent;
    }

    private async Task<NoticeChannel> Email(
        Guid userId, IReadOnlyList<AlertOfferReadModel> offers, IReadOnlyList<DeadlineOffer> due, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(userId), cancellationToken);
        if (me is not { EmailVerified: true, Email: { } address })
        {
            return NoticeChannel.None;
        }

        var mine = await queries.Send(new ListMyJobAlertsQuery(userId), cancellationToken);
        var others = new AlertOthers(mine.Alerts.Sum(a => a.Others.Offers), mine.Alerts.Sum(a => a.Others.Credits));
        return await mailer.Send(new NoticeEmail(address, me.UiLanguage, offers, due, links.Alerts, others), cancellationToken)
            ? NoticeChannel.Email
            : NoticeChannel.None;
    }
}