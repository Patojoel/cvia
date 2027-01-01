using CvIa.Application.Shared;
using CvIa.Infrastructure.Admin;
using CvIa.Infrastructure.Billing;
using CvIa.Infrastructure.Cv;
using CvIa.Infrastructure.DataExport;
using CvIa.Infrastructure.Documents;
using CvIa.Infrastructure.Identity;
using CvIa.Infrastructure.JobAlerts;
using CvIa.Infrastructure.JobApplications;
using CvIa.Infrastructure.JobCatalog;
using CvIa.Infrastructure.JobOffers;
using CvIa.Infrastructure.JobSearches;
using CvIa.Infrastructure.Notifications;
using CvIa.Infrastructure.Portfolios;
using CvIa.Infrastructure.Referrals;
using CvIa.Infrastructure.Shared;
using CvIa.Infrastructure.Shared.DomainEvents;
using CvIa.Infrastructure.Shared.Images;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.Infrastructure.Sharing;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CvIa")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:CvIa est absente. En local : dotnet user-secrets set \"ConnectionStrings:CvIa\" \"...\"");

        services.AddDbContext<CvIaDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention());
        services.AddScoped<DomainEventBuffer>();
        services.AddScoped<ICommandDispatcher>(provider =>
            new TransactionalCommandDispatcher(
                provider.GetRequiredService<CvIaDbContext>(),
                provider,
                provider.GetRequiredService<DomainEventBuffer>(),
                provider.GetRequiredService<ILogger<TransactionalCommandDispatcher>>()));

        services.AddScoped<IQueryDispatcher, QueryDispatcher>();

        services.AddOptions<OutboxOptions>().BindConfiguration(OutboxOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(ReferralsIntegrationEvents.Register(
            CvIntegrationEvents.Register(BillingIntegrationEvents.Register(IdentityIntegrationEvents.Register(new IntegrationEventTypes())))));
        services.AddScoped<OutboxWriter>();
        services.AddSingleton<OutboxProcessor>();
        services.AddHostedService<OutboxRelay>();
        services.AddSingleton<RenderingLimit>();
        services.AddSingleton<ImageRedrawer>();

        services.AddIdentityInfrastructure();
        services.AddDataExportInfrastructure();
        services.AddBillingInfrastructure();
        services.AddAiInfrastructure();
        services.AddCvInfrastructure();
        services.AddDocumentsInfrastructure();
        services.AddJobOffersInfrastructure();
        services.AddJobSearchesInfrastructure();
        services.AddJobApplicationsInfrastructure();
        services.AddJobCatalogInfrastructure();
        services.AddPortfoliosInfrastructure();
        services.AddSharingInfrastructure();
        services.AddReferralsInfrastructure();
        services.AddJobAlertsInfrastructure();
        services.AddNotificationsInfrastructure();
        services.AddAdminInfrastructure();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IIdGenerator, GuidV7IdGenerator>();

        return services;
    }
}