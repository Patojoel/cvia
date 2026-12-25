using CvIa.Application.Notifications;
using CvIa.Application.Notifications.Commands.DeletePushSubscription;
using CvIa.Application.Notifications.Commands.RecordDailyNotice;
using CvIa.Application.Notifications.Commands.SavePushSubscription;
using CvIa.Application.Notifications.Commands.SetDeadlineReminders;
using CvIa.Application.Notifications.Ports;
using CvIa.Application.Notifications.Queries.GetMyNotifications;
using CvIa.Application.Shared;
using CvIa.Domain.Notifications;
using CvIa.Infrastructure.Notifications.Daily;
using CvIa.Infrastructure.Notifications.Mail;
using CvIa.Infrastructure.Notifications.Persistence;
using CvIa.Infrastructure.Notifications.Push;
using CvIa.Infrastructure.Notifications.Readers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Notifications;

internal static class NotificationsServiceCollectionExtensions
{
    /// <summary>UC-103 et UC-104 : prévenir un candidat, une fois par jour au plus, sur son téléphone ou par e-mail.</summary>
    public static IServiceCollection AddNotificationsInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<DailyNoticeOptions>().BindConfiguration(DailyNoticeOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<DailyNoticeRunner>();
        services.AddHostedService<DailyNoticeService>();
        services.AddScoped<DailyNoticeSender>();

        services.AddOptions<PushOptions>().BindConfiguration(PushOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<PushOptions>, PushOptionsValidator>();
        // L'adresse appelée est un secret : aucun log du client HTTP. Aucune redirection : l'adresse vérifiée est celle qu'on appelle.
        services.AddHttpClient(WebPush.ClientName, WebPush.Configure)
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddSingleton<INoticePush, WebPush>();
        services.AddSingleton<INoticeMailer, SmtpNoticeMailer>();

        services.AddScoped<IPushSubscriptionRepository, EfPushSubscriptionRepository>();
        services.AddScoped<IDailyNoticeRepository, EfDailyNoticeRepository>();
        services.AddScoped<IDeadlineReminders, EfDeadlineReminders>();
        services.AddScoped<IDeadlineOffersReader, SqlDeadlineOffersReader>();
        services.AddScoped<ICommandHandler<RecordDailyNoticeCommand, RecordDailyNoticeResponse>, RecordDailyNoticeHandler>();
        services.AddScoped<ICommandHandler<SavePushSubscriptionCommand, SavePushSubscriptionResponse>, SavePushSubscriptionHandler>();
        services.AddScoped<ICommandHandler<DeletePushSubscriptionCommand, DeletePushSubscriptionResponse>, DeletePushSubscriptionHandler>();
        services.AddScoped<ICommandHandler<SetDeadlineRemindersCommand, SetDeadlineRemindersResponse>, SetDeadlineRemindersHandler>();
        services.AddScoped<IQueryHandler<GetMyNotificationsQuery, NotificationsReadModel>, GetMyNotificationsHandler>();
        return services;
    }
}