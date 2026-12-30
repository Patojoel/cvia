using CvIa.Application.Ai.Ports;
using CvIa.Application.JobApplications;
using CvIa.Application.JobApplications.Commands.DeleteApplication;
using CvIa.Application.JobApplications.Commands.ForgetWrittenMessages;
using CvIa.Application.JobApplications.Commands.HideOffer;
using CvIa.Application.JobApplications.Commands.RecordApplicationStep;
using CvIa.Application.JobApplications.Commands.RequestWrittenMessage;
using CvIa.Application.JobApplications.Commands.SaveWrittenMessage;
using CvIa.Application.JobApplications.Commands.SendApplication;
using CvIa.Application.JobApplications.Commands.SendFollowUp;
using CvIa.Application.JobApplications.Commands.WriteApplicationNote;
using CvIa.Application.JobApplications.Jobs;
using CvIa.Application.JobApplications.Queries.GetApplicationDraft;
using CvIa.Application.JobApplications.Queries.GetFollowUpDraft;
using CvIa.Application.JobApplications.Queries.GetMyApplication;
using CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;
using CvIa.Application.JobApplications.Queries.ListMyApplications;
using CvIa.Application.JobApplications.Queries.ListMyOffers;
using CvIa.Application.JobApplications.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.JobApplications;
using CvIa.Infrastructure.JobApplications.Persistence;
using CvIa.Infrastructure.JobApplications.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.JobApplications;

internal static class JobApplicationsServiceCollectionExtensions
{
    /// <summary>UC-090 à UC-092 : postuler, suivre, relancer.</summary>
    public static IServiceCollection AddJobApplicationsInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IJobApplicationRepository, EfJobApplicationRepository>();
        services.AddSingleton<ExpiredContactsPurger>();
        services.AddHostedService<ExpiredContactsPurgeService>();

        services.AddScoped<ICommandHandler<SendApplicationCommand, ApplicationSentResponse>, SendApplicationHandler>();
        services.AddScoped<ICommandHandler<SendFollowUpCommand, ApplicationSentResponse>, SendFollowUpHandler>();
        services.AddScoped<ICommandHandler<RecordApplicationStepCommand, ApplicationChangedResponse>, RecordApplicationStepHandler>();
        services.AddScoped<ICommandHandler<WriteApplicationNoteCommand, ApplicationChangedResponse>, WriteApplicationNoteHandler>();
        services.AddScoped<ICommandHandler<DeleteApplicationCommand, DeleteApplicationResponse>, DeleteApplicationHandler>();

        services.AddScoped<IHiddenOfferRepository, EfHiddenOfferRepository>();
        services.AddScoped<ICommandHandler<HideOfferCommand, HideOfferResponse>, HideOfferHandler>();
        services.AddScoped<IMyOffersReader, SqlMyOffersReader>();
        services.AddScoped<IQueryHandler<ListMyOffersQuery, IReadOnlyList<MyOfferReadModel>>, ListMyOffersHandler>();

        services.AddScoped<IWrittenMessageRepository, EfWrittenMessageRepository>();
        services.AddScoped<ICommandHandler<RequestWrittenMessageCommand, RequestWrittenMessageResponse>, RequestWrittenMessageHandler>();
        services.AddScoped<ICommandHandler<SaveWrittenMessageCommand, SaveWrittenMessageResponse>, SaveWrittenMessageHandler>();
        services.AddScoped<IAiJobExecutor, WrittenMessageExecutor>();
        services.AddScoped<ICommandHandler<ForgetWrittenMessagesCommand, ForgetWrittenMessagesResponse>, ForgetWrittenMessagesHandler>();
        services.AddScoped<IIntegrationEventConsumer<GlobalCvDeleted>, WhenGlobalCvDeleted>();

        services.AddScoped<IMyWrittenMessagesReader, SqlMyWrittenMessagesReader>();
        services.AddScoped<IQueryHandler<GetMyWrittenMessageQuery, WrittenMessageReadModel>, GetMyWrittenMessageHandler>();
        services.AddScoped<IMyApplicationsReader, SqlMyApplicationsReader>();
        services.AddScoped<IMyApplicationReader, SqlMyApplicationReader>();
        services.AddScoped<IQueryHandler<ListMyApplicationsQuery, ApplicationsReadModel>, ListMyApplicationsHandler>();
        services.AddScoped<IQueryHandler<GetMyApplicationQuery, ApplicationReadModel>, GetMyApplicationHandler>();
        services.AddScoped<IQueryHandler<GetApplicationDraftQuery, ApplicationDraftReadModel>, GetApplicationDraftHandler>();
        services.AddScoped<IQueryHandler<GetFollowUpDraftQuery, ApplicationDraftReadModel>, GetFollowUpDraftHandler>();
        return services;
    }
}