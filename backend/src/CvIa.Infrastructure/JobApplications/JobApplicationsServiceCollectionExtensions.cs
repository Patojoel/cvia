using CvIa.Application.JobApplications;
using CvIa.Application.JobApplications.Commands.DeleteApplication;
using CvIa.Application.JobApplications.Commands.RecordApplicationSend;
using CvIa.Application.JobApplications.Commands.RecordApplicationStep;
using CvIa.Application.JobApplications.Commands.RecordFollowUp;
using CvIa.Application.JobApplications.Commands.SendApplication;
using CvIa.Application.JobApplications.Commands.SendFollowUp;
using CvIa.Application.JobApplications.Commands.WithdrawApplicationSend;
using CvIa.Application.JobApplications.Commands.WriteApplicationNote;
using CvIa.Application.JobApplications.Ports;
using CvIa.Application.JobApplications.Queries.GetApplicationDraft;
using CvIa.Application.JobApplications.Queries.GetFollowUpDraft;
using CvIa.Application.JobApplications.Queries.GetMyApplication;
using CvIa.Application.JobApplications.Queries.ListMyApplications;
using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Infrastructure.JobApplications.Mailing;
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
        services.AddSingleton<IApplicationMailer, SmtpApplicationMailer>();
        services.AddSingleton<ExpiredContactsPurger>();
        services.AddHostedService<ExpiredContactsPurgeService>();

        services.AddScoped<ICommandHandler<SendApplicationCommand, ApplicationSentResponse>, SendApplicationHandler>();
        services.AddScoped<ICommandHandler<RecordApplicationSendCommand, ApplicationSendRecorded>, RecordApplicationSendHandler>();
        services.AddScoped<ICommandHandler<WithdrawApplicationSendCommand, ApplicationSentResponse>, WithdrawApplicationSendHandler>();
        services.AddScoped<ICommandHandler<SendFollowUpCommand, ApplicationSentResponse>, SendFollowUpHandler>();
        services.AddScoped<ICommandHandler<RecordFollowUpCommand, ApplicationSendRecorded>, RecordFollowUpHandler>();
        services.AddScoped<ICommandHandler<RecordApplicationStepCommand, ApplicationChangedResponse>, RecordApplicationStepHandler>();
        services.AddScoped<ICommandHandler<WriteApplicationNoteCommand, ApplicationChangedResponse>, WriteApplicationNoteHandler>();
        services.AddScoped<ICommandHandler<DeleteApplicationCommand, DeleteApplicationResponse>, DeleteApplicationHandler>();

        services.AddScoped<IMyApplicationsReader, SqlMyApplicationsReader>();
        services.AddScoped<IMyApplicationReader, SqlMyApplicationReader>();
        services.AddScoped<IQueryHandler<ListMyApplicationsQuery, ApplicationsReadModel>, ListMyApplicationsHandler>();
        services.AddScoped<IQueryHandler<GetMyApplicationQuery, ApplicationReadModel>, GetMyApplicationHandler>();
        services.AddScoped<IQueryHandler<GetApplicationDraftQuery, ApplicationDraftReadModel>, GetApplicationDraftHandler>();
        services.AddScoped<IQueryHandler<GetFollowUpDraftQuery, ApplicationDraftReadModel>, GetFollowUpDraftHandler>();
        return services;
    }
}