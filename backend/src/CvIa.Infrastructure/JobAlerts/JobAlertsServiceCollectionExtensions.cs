using CvIa.Application.JobAlerts;
using CvIa.Application.JobAlerts.Commands.DeleteJobAlert;
using CvIa.Application.JobAlerts.Commands.GiveAlertOffers;
using CvIa.Application.JobAlerts.Commands.ObtainAlertOffers;
using CvIa.Application.JobAlerts.Commands.OpenAlertOffer;
using CvIa.Application.JobAlerts.Commands.SaveJobAlert;
using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;
using CvIa.Infrastructure.JobAlerts.Persistence;
using CvIa.Infrastructure.JobAlerts.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.JobAlerts;

internal static class JobAlertsServiceCollectionExtensions
{
    /// <summary>UC-103, UC-121 A1 à A3 : recevoir les offres de la nuit proches de son CV. Le tour du jour est lancé par <c>Notifications</c>.</summary>
    public static IServiceCollection AddJobAlertsInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IJobAlertRepository, EfJobAlertRepository>();
        services.AddScoped<IJobAlertOfferRepository, EfJobAlertOfferRepository>();
        services.AddScoped<AlertNight>();
        services.AddScoped<AlertOfferFinder>();
        services.AddScoped<ICommandHandler<SaveJobAlertCommand, SaveJobAlertResponse>, SaveJobAlertHandler>();
        services.AddScoped<ICommandHandler<DeleteJobAlertCommand, DeleteJobAlertResponse>, DeleteJobAlertHandler>();
        services.AddScoped<ICommandHandler<GiveAlertOffersCommand, GiveAlertOffersResponse>, GiveAlertOffersHandler>();
        services.AddScoped<ICommandHandler<ObtainAlertOffersCommand, ObtainOffersResponse>, ObtainAlertOffersHandler>();
        services.AddScoped<ICommandHandler<OpenAlertOfferCommand, SubmitJobOfferResponse>, OpenAlertOfferHandler>();

        services.AddScoped<IMyJobAlertsReader, SqlMyJobAlertsReader>();
        services.AddScoped<IQueryHandler<ListMyJobAlertsQuery, JobAlertsReadModel>, ListMyJobAlertsHandler>();
        return services;
    }
}