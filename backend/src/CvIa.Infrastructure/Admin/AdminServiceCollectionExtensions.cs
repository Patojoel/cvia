using CvIa.Application.Admin.Commands.OpenSupportAccountView;
using CvIa.Application.Admin.Commands.RecordAdminAction;
using CvIa.Application.Admin.Queries.GetAiCosts;
using CvIa.Application.Admin.Queries.GetBetaMetrics;
using CvIa.Application.Admin.Queries.GetCountryCreditPacks;
using CvIa.Application.Admin.Queries.GetCountryPaymentMethods;
using CvIa.Application.Admin.Queries.GetSupportAccountView;
using CvIa.Application.Admin.Queries.ListAdminAuditEntries;
using CvIa.Application.Admin.Queries.ListCountrySettings;
using CvIa.Application.Admin.Queries.ListPrompts;
using CvIa.Application.Admin.Queries.SearchAccounts;
using CvIa.Application.Admin.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Admin;
using CvIa.Domain.Shared;
using CvIa.Infrastructure.Admin.Persistence;
using CvIa.Infrastructure.Admin.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Admin;

internal static class AdminServiceCollectionExtensions
{
    public static IServiceCollection AddAdminInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IAdminAuditRepository, EfAdminAuditRepository>();
        services.AddScoped<ICommandHandler<RecordAdminActionCommand, RecordAdminActionResponse>, RecordAdminActionHandler>();
        services.AddScoped<IDomainEventSubscriber<IAdministrativeAction>, WhenAdministrativeActionTaken>();

        services.AddScoped<IListAdminAuditEntriesReader, SqlListAdminAuditEntriesReader>();
        services.AddScoped<IQueryHandler<ListAdminAuditEntriesQuery, AdminAuditEntriesReadModel>, ListAdminAuditEntriesHandler>();

        services.AddScoped<IAiCostsReader, SqlAiCostsReader>();
        services.AddScoped<IQueryHandler<GetAiCostsQuery, AiCostsReadModel>, GetAiCostsHandler>();

        services.AddScoped<IBetaMetricsReader, SqlBetaMetricsReader>();
        services.AddScoped<IQueryHandler<GetBetaMetricsQuery, BetaMetricsReadModel>, GetBetaMetricsHandler>();

        services.AddScoped<IPromptsReader, SqlPromptsReader>();
        services.AddScoped<IQueryHandler<ListPromptsQuery, PromptsReadModel>, ListPromptsHandler>();

        services.AddScoped<ISearchAccountsReader, SqlSearchAccountsReader>();
        services.AddScoped<IQueryHandler<SearchAccountsQuery, AccountSearchReadModel>, SearchAccountsHandler>();
        services.AddScoped<ISupportAccountViewReader, SqlSupportAccountViewReader>();
        services.AddScoped<IQueryHandler<GetSupportAccountViewQuery, SupportAccountViewReadModel>, GetSupportAccountViewHandler>();
        services.AddScoped<ICommandHandler<OpenSupportAccountViewCommand, OpenSupportAccountViewResponse>, OpenSupportAccountViewHandler>();

        services.AddScoped<ICountryCreditPacksReader, SqlCountryCreditPacksReader>();
        services.AddScoped<IQueryHandler<GetCountryCreditPacksQuery, CountryCreditPacksReadModel>, GetCountryCreditPacksHandler>();
        services.AddScoped<ICountryPaymentMethodsReader, SqlCountryPaymentMethodsReader>();
        services.AddScoped<IQueryHandler<GetCountryPaymentMethodsQuery, CountryPaymentMethodsReadModel>, GetCountryPaymentMethodsHandler>();
        services.AddScoped<IListCountrySettingsReader, SqlListCountrySettingsReader>();
        services.AddScoped<IQueryHandler<ListCountrySettingsQuery, CountrySettingsReadModel>, ListCountrySettingsHandler>();
        return services;
    }
}