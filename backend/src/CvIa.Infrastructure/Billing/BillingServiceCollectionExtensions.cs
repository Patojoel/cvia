using CvIa.Application.Billing.Commands.AddCreditPack;
using CvIa.Application.Billing.Commands.AdjustCredits;
using CvIa.Application.Billing.Commands.DebitReservedCredits;
using CvIa.Application.Billing.Commands.ExpireWelcomeBonus;
using CvIa.Application.Billing.Commands.FeatureCreditPack;
using CvIa.Application.Billing.Commands.GrantReferralBonus;
using CvIa.Application.Billing.Commands.GrantWelcomeBonus;
using CvIa.Application.Billing.Commands.PurchaseCredits;
using CvIa.Application.Billing.Commands.RecordPaymentLaunch;
using CvIa.Application.Billing.Commands.RefundReservedCredits;
using CvIa.Application.Billing.Commands.RequestPayment;
using CvIa.Application.Billing.Commands.ReserveCredits;
using CvIa.Application.Billing.Commands.ReviseCreditPack;
using CvIa.Application.Billing.Commands.SavePaymentMethodOpen;
using CvIa.Application.Billing.Commands.SetCreditPackSale;
using CvIa.Application.Billing.Commands.SetPaymentMethodOpen;
using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Commands.SetUsdExchangeRate;
using CvIa.Application.Billing.Commands.SetWelcomeBonus;
using CvIa.Application.Billing.Commands.SpendCredits;
using CvIa.Application.Billing.Commands.StartPayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Application.Billing.Queries.GetMyCredits;
using CvIa.Application.Billing.Queries.GetMyPayment;
using CvIa.Application.Billing.Queries.GetMyPaymentMethods;
using CvIa.Application.Billing.Queries.HasPendingPayment;
using CvIa.Application.Billing.Queries.ListMyCreditEntries;
using CvIa.Application.Billing.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Identity;
using CvIa.Domain.Referrals;
using CvIa.Infrastructure.Billing.Credits;
using CvIa.Infrastructure.Billing.Payments;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.Infrastructure.Billing.Readers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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

        services.AddScoped<ICommandHandler<GrantReferralBonusCommand, GrantReferralBonusResponse>, GrantReferralBonusHandler>();
        services.AddScoped<IIntegrationEventConsumer<ReferralRewarded>, WhenReferralRewardedForReferred>();
        services.AddScoped<IIntegrationEventConsumer<ReferralRewarded>, WhenReferralRewardedForReferrer>();

        services.AddScoped<IMyCreditsReader, EfMyCreditsReader>();
        services.AddScoped<IQueryHandler<GetMyCreditsQuery, MyCreditsReadModel>, GetMyCreditsHandler>();

        services.AddScoped<IListMyCreditEntriesReader, EfListMyCreditEntriesReader>();
        services.AddScoped<IQueryHandler<ListMyCreditEntriesQuery, MyCreditEntriesReadModel>, ListMyCreditEntriesHandler>();

        services.AddScoped<ICreditPacksReader, SqlCreditPacksReader>();
        services.AddScoped<IQueryHandler<GetMyCreditPacksQuery, CreditPacksReadModel>, GetMyCreditPacksHandler>();

        AddCreditLifecycle(services);
        AddCountrySettings(services);
        AddPayments(services);
        return services;
    }

    /// <summary>UC-077 à UC-079 : les réglages de recharge d'un pays, modifiés par l'admin.</summary>
    private static void AddCountrySettings(IServiceCollection services)
    {
        services.AddScoped<IBillingCountryRepository, EfBillingCountryRepository>();
        services.AddScoped<ICommandHandler<AddCreditPackCommand, AddCreditPackResponse>, AddCreditPackHandler>();
        services.AddScoped<ICommandHandler<ReviseCreditPackCommand, ReviseCreditPackResponse>, ReviseCreditPackHandler>();
        services.AddScoped<ICommandHandler<FeatureCreditPackCommand, FeatureCreditPackResponse>, FeatureCreditPackHandler>();
        services.AddScoped<ICommandHandler<SetCreditPackSaleCommand, SetCreditPackSaleResponse>, SetCreditPackSaleHandler>();
        services.AddScoped<ICommandHandler<SavePaymentMethodOpenCommand, SavePaymentMethodOpenResponse>, SavePaymentMethodOpenHandler>();
        services.AddScoped<ICommandHandler<SetPaymentMethodOpenCommand, SetPaymentMethodOpenResponse>, SetPaymentMethodOpenHandler>();
        services.AddScoped<ICommandHandler<SetWelcomeBonusCommand, SetWelcomeBonusResponse>, SetWelcomeBonusHandler>();
        services.AddScoped<IUsdExchangeRateRepository, EfUsdExchangeRateRepository>();
        services.AddScoped<ICommandHandler<SetUsdExchangeRateCommand, SetUsdExchangeRateResponse>, SetUsdExchangeRateHandler>();
    }

    /// <summary>UC-024 (échéance des crédits offerts) et UC-025 (réserver, débiter, rendre ; sans route, pour les tâches IA).</summary>
    private static void AddCreditLifecycle(IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<ExpireWelcomeBonusCommand, ExpireWelcomeBonusResponse>, ExpireWelcomeBonusHandler>();
        services.AddScoped<ICommandHandler<AdjustCreditsCommand, AdjustCreditsResponse>, AdjustCreditsHandler>();
        services.AddScoped<ICommandHandler<ReserveCreditsCommand, ReserveCreditsResponse>, ReserveCreditsHandler>();
        services.AddScoped<ICommandHandler<SpendCreditsCommand, SpendCreditsResponse>, SpendCreditsHandler>();
        services.AddScoped<ICommandHandler<DebitReservedCreditsCommand, DebitReservedCreditsResponse>, DebitReservedCreditsHandler>();
        services.AddScoped<ICommandHandler<RefundReservedCreditsCommand, RefundReservedCreditsResponse>, RefundReservedCreditsHandler>();

        services.AddOptions<CreditExpiryOptions>().BindConfiguration(CreditExpiryOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<WelcomeBonusExpirer>();
        services.AddHostedService<WelcomeBonusExpiryService>();
    }

    private static void AddPayments(IServiceCollection services)
    {
        services.AddOptions<PaymentOptions>().BindConfiguration(PaymentOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<PaymentOptions>, PaymentOptionsValidator>();

        // Le simulateur n'est branché que sur demande (Development, Test), Notch Pay que si ses deux clés sont réglées.
        services.AddSingleton<SimulatedPaymentProvider>();
        services.AddSingleton<NotchPayPaymentProvider>();
        services.AddHttpClient(NotchPayPaymentProvider.ClientName, (provider, client) =>
                NotchPayPaymentProvider.Configure(client, provider.GetRequiredService<IOptions<PaymentOptions>>().Value.NotchPay))
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddSingleton<IEnumerable<IPaymentProvider>>(PluggedProviders);
        services.AddSingleton<IPaymentProviders, PaymentProviders>();
        services.AddSingleton<IPaymentAlerts, LogPaymentAlerts>();

        services.AddScoped<IPaymentCatalog, EfPaymentCatalog>();
        services.AddScoped<IPaymentRepository, EfPaymentRepository>();
        services.AddScoped<IPayerRequests, EfPayerRequests>();
        services.AddScoped<ICommandHandler<StartPaymentCommand, StartPaymentResponse>, StartPaymentHandler>();
        services.AddScoped<ICommandHandler<RequestPaymentCommand, RequestPaymentResponse>, RequestPaymentHandler>();
        services.AddScoped<ICommandHandler<RecordPaymentLaunchCommand, RecordPaymentLaunchResponse>, RecordPaymentLaunchHandler>();
        services.AddScoped<ICommandHandler<SettlePaymentCommand, SettlePaymentResponse>, SettlePaymentHandler>();
        services.AddScoped<ICommandHandler<PurchaseCreditsCommand, PurchaseCreditsResponse>, PurchaseCreditsHandler>();
        services.AddScoped<IIntegrationEventConsumer<PaymentConfirmed>, WhenPaymentConfirmed>();

        services.AddScoped<IPaymentMethodsReader, EfPaymentMethodsReader>();
        services.AddScoped<IQueryHandler<GetMyPaymentMethodsQuery, PaymentMethodsReadModel>, GetMyPaymentMethodsHandler>();
        services.AddScoped<IMyPaymentReader, SqlMyPaymentReader>();
        services.AddScoped<IQueryHandler<GetMyPaymentQuery, PaymentReadModel>, GetMyPaymentHandler>();
        services.AddScoped<IPendingPaymentReader, SqlPendingPaymentReader>();
        services.AddScoped<IQueryHandler<HasPendingPaymentQuery, PendingPaymentReadModel>, HasPendingPaymentHandler>();

        services.AddSingleton<PaymentReconciler>();
        services.AddHostedService<PaymentReconciliationService>();
    }

    private static List<IPaymentProvider> PluggedProviders(IServiceProvider services)
    {
        var settings = services.GetRequiredService<IOptions<PaymentOptions>>().Value;
        List<IPaymentProvider> plugged = [];
        if (settings.EnableSimulator)
        {
            plugged.Add(services.GetRequiredService<SimulatedPaymentProvider>());
        }

        if (settings.NotchPay.IsConfigured)
        {
            plugged.Add(services.GetRequiredService<NotchPayPaymentProvider>());
        }

        return plugged;
    }
}