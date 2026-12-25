using CvIa.Application.JobAlerts;
using CvIa.Application.JobAlerts.Commands.DeleteJobAlert;
using CvIa.Application.JobAlerts.Commands.KeepAlertSearch;
using CvIa.Application.JobAlerts.Commands.OpenAlertOffer;
using CvIa.Application.JobAlerts.Commands.SaveAlertOffers;
using CvIa.Application.JobAlerts.Commands.SaveJobAlert;
using CvIa.Application.JobAlerts.Ports;
using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;
using CvIa.Infrastructure.JobAlerts.Persistence;
using CvIa.Infrastructure.JobAlerts.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.JobAlerts;

internal static class JobAlertsServiceCollectionExtensions
{
    /// <summary>UC-103 : recevoir les nouvelles offres proches de son CV. Le tour du jour est lancé par <c>Notifications</c>.</summary>
    public static IServiceCollection AddJobAlertsInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<JobAlertsOptions>().BindConfiguration(JobAlertsOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddScoped<IJobAlertRepository, EfJobAlertRepository>();
        services.AddScoped<IJobAlertOfferRepository, EfJobAlertOfferRepository>();
        services.AddScoped<IAlertSearches, EfAlertSearches>();
        services.AddScoped<IReadOffersReader, EfReadOffersReader>();
        services.AddScoped<AlertOfferFinder>();
        services.AddScoped<ICommandHandler<SaveJobAlertCommand, SaveJobAlertResponse>, SaveJobAlertHandler>();
        services.AddScoped<ICommandHandler<DeleteJobAlertCommand, DeleteJobAlertResponse>, DeleteJobAlertHandler>();
        services.AddScoped<ICommandHandler<OpenAlertOfferCommand, SubmitJobOfferResponse>, OpenAlertOfferHandler>();
        services.AddScoped<ICommandHandler<KeepAlertSearchCommand, KeepAlertSearchResponse>, KeepAlertSearchHandler>();
        services.AddScoped<ICommandHandler<SaveAlertOffersCommand, SaveAlertOffersResponse>, SaveAlertOffersHandler>();

        services.AddScoped<IMyJobAlertsReader, SqlMyJobAlertsReader>();
        services.AddScoped<IQueryHandler<ListMyJobAlertsQuery, JobAlertsReadModel>, ListMyJobAlertsHandler>();
        return services;
    }
}