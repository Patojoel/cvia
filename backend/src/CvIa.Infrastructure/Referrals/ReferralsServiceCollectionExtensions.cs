using CvIa.Application.Referrals.Commands.GiveReferralCode;
using CvIa.Application.Referrals.Commands.LinkReferral;
using CvIa.Application.Referrals.Commands.RewardReferral;
using CvIa.Application.Referrals.Ports;
using CvIa.Application.Referrals.Queries.GetMyReferral;
using CvIa.Application.Referrals.Subscribers;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Identity;
using CvIa.Domain.Referrals;
using CvIa.Infrastructure.Referrals.Persistence;
using CvIa.Infrastructure.Referrals.Readers;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.Infrastructure.Referrals;

internal static class ReferralsServiceCollectionExtensions
{
    /// <summary>UC-105 et UC-106 : le code d'un compte, ses filleuls, la récompense. Les crédits sont donnés par <c>Billing</c>.</summary>
    public static IServiceCollection AddReferralsInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IReferralCodes, ReferralCodes>();
        services.AddScoped<IReferralCodeRepository, EfReferralCodeRepository>();
        services.AddScoped<IReferralRepository, EfReferralRepository>();
        services.AddScoped<ICommandHandler<GiveReferralCodeCommand, GiveReferralCodeResponse>, GiveReferralCodeHandler>();
        services.AddScoped<ICommandHandler<LinkReferralCommand, LinkReferralResponse>, LinkReferralHandler>();
        services.AddScoped<ICommandHandler<RewardReferralCommand, RewardReferralResponse>, RewardReferralHandler>();
        services.AddScoped<IIntegrationEventConsumer<UserRegistered>, WhenUserRegisteredGiveCode>();
        services.AddScoped<IIntegrationEventConsumer<UserRegistered>, WhenUserRegisteredLinkReferral>();
        services.AddScoped<IIntegrationEventConsumer<PaymentConfirmed>, WhenPaymentConfirmed>();

        services.AddScoped<IMyReferralReader, SqlMyReferralReader>();
        services.AddScoped<IQueryHandler<GetMyReferralQuery, MyReferralReadModel>, GetMyReferralHandler>();
        return services;
    }
}