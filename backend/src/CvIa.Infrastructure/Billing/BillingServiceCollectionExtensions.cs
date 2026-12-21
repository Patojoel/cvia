using CvIa.Application.Billing.Commands.GrantWelcomeBonus;
using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Application.Billing.Queries.GetMyCredits;
using CvIa.Application.Billing.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Identity;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.Infrastructure.Billing.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Billing;

internal static class BillingServiceCollectionExtensions
{
    public static IServiceCollection AddBillingInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<ICreditAccountRepository, EfCreditAccountRepository>();
        services.AddScoped<IWelcomeBonusGrants, EfWelcomeBonusGrants>();
        services.AddScoped<IWelcomeBonusSettings, EfWelcomeBonusSettings>();
        services.AddScoped<ICommandHandler<GrantWelcomeBonusCommand, GrantWelcomeBonusResponse>, GrantWelcomeBonusHandler>();
        services.AddScoped<IIntegrationEventConsumer<PhoneNumberVerified>, WhenPhoneNumberVerified>();

        services.AddScoped<IMyCreditsReader, EfMyCreditsReader>();
        services.AddScoped<IQueryHandler<GetMyCreditsQuery, MyCreditsReadModel>, GetMyCreditsHandler>();

        services.AddScoped<ICreditPacksReader, EfCreditPacksReader>();
        services.AddScoped<IQueryHandler<GetMyCreditPacksQuery, CreditPacksReadModel>, GetMyCreditPacksHandler>();
        return services;
    }
}