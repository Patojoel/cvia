using CvIa.Application.Identity.Commands.AddPhoneNumber;
using CvIa.Application.Identity.Commands.ChangeCountry;
using CvIa.Application.Identity.Commands.ChangeCountryDefaultLanguage;
using CvIa.Application.Identity.Commands.ChangeUiLanguage;
using CvIa.Application.Identity.Commands.ConfirmEmail;
using CvIa.Application.Identity.Commands.DeleteAccount;
using CvIa.Application.Identity.Commands.DeleteAccountWithGoogle;
using CvIa.Application.Identity.Commands.GrantAdminRole;
using CvIa.Application.Identity.Commands.IssueAccountDeletionCode;
using CvIa.Application.Identity.Commands.IssuePhoneNumberCode;
using CvIa.Application.Identity.Commands.IssueSignInCode;
using CvIa.Application.Identity.Commands.LinkGoogle;
using CvIa.Application.Identity.Commands.LogOut;
using CvIa.Application.Identity.Commands.PurgeDeletedAccount;
using CvIa.Application.Identity.Commands.RenewSession;
using CvIa.Application.Identity.Commands.RequestAccountDeletionCode;
using CvIa.Application.Identity.Commands.RequestEmailConfirmation;
using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Application.Identity.Commands.RevokeAdminRole;
using CvIa.Application.Identity.Commands.SignInWithGoogle;
using CvIa.Application.Identity.Commands.SignInWithOtp;
using CvIa.Application.Identity.Commands.WithdrawOtpCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Identity.Queries.ListActiveCountries;
using CvIa.Application.Identity.Queries.NormalizePhoneNumber;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Infrastructure.Identity.Deletion;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.Identity.Providers;
using CvIa.Infrastructure.Identity.Readers;
using CvIa.Infrastructure.Identity.Tokens;
using CvIa.Infrastructure.Shared.Email;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace CvIa.Infrastructure.Identity;

internal static class IdentityServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services)
    {
        services.AddOptions<SmtpOptions>().BindConfiguration(SmtpOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();
        services.AddOptions<OtpOptions>().BindConfiguration(OtpOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<OtpOptions>, OtpOptionsValidator>();

        services.AddOptions<ConsentOptions>().BindConfiguration(ConsentOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<IdentitySecretsOptions>()
            .BindConfiguration(IdentitySecretsOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                secrets => secrets.DecodeHashingKey() is not null,
                $"Identity:Secrets:HashingKey doit être du base64 d'au moins {IdentitySecretsOptions.MinHashingKeyBytes} octets (openssl rand -base64 32).")
            .ValidateOnStart();

        services.AddSingleton(provider =>
        {
            var otp = provider.GetRequiredService<IOptions<OtpOptions>>().Value;
            return new OtpPolicy(
                TimeSpan.FromSeconds(otp.CodeLifetimeSeconds),
                TimeSpan.FromSeconds(otp.ResendDelaySeconds),
                TimeSpan.FromMinutes(otp.WindowMinutes),
                otp.MaxCodesPerNumber,
                otp.MaxCodesPerNumberAndDevice,
                otp.MaxCodesPerDevice,
                otp.MaxAttempts,
                TimeSpan.FromMinutes(otp.LockoutMinutes),
                TimeSpan.FromSeconds(otp.VerificationReplaySeconds),
                otp.DailyBudgetPerCountry ?? OtpOptions.DefaultDailyBudget,
                otp.MaxCodesPerNumberPerDay);
        });
        services.AddSingleton(provider => new ConsentPolicy(provider.GetRequiredService<IOptions<ConsentOptions>>().Value.TermsVersion));

        services.AddOptions<SessionOptions>().BindConfiguration(SessionOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(provider =>
        {
            var session = provider.GetRequiredService<IOptions<SessionOptions>>().Value;
            return new SessionPolicy(TimeSpan.FromDays(session.LifetimeDays), TimeSpan.FromSeconds(session.PreviousTokenGraceSeconds));
        });

        AddGoogle(services);

        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IRefreshTokenGenerator, RandomRefreshTokenGenerator>();
        AddOtpSending(services);
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IEmailConfirmationTokenGenerator, RandomEmailConfirmationTokenGenerator>();
        services.AddSingleton<IOneTimeCodeGenerator, RandomOneTimeCodeGenerator>();
        services.AddSingleton<IIdentityHasher, HmacIdentityHasher>();

        services.AddScoped<ICountryRepository, EfCountryRepository>();
        services.AddScoped<IOneTimeCodeRepository, EfOneTimeCodeRepository>();
        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<ISessionRepository, EfSessionRepository>();
        services.AddScoped<ICommandHandler<SignInWithOtpCommand, SignInWithOtpResponse>, SignInWithOtpHandler>();
        services.AddScoped<ICommandHandler<SignInWithGoogleCommand, SignInWithGoogleResponse>, SignInWithGoogleHandler>();
        services.AddScoped<ICommandHandler<RenewSessionCommand, RenewSessionResponse>, RenewSessionHandler>();
        services.AddScoped<ICommandHandler<LogOutCommand, LogOutResponse>, LogOutHandler>();
        services.AddScoped<ICommandHandler<ChangeUiLanguageCommand, ChangeUiLanguageResponse>, ChangeUiLanguageHandler>();
        services.AddScoped<ICommandHandler<RequestOtpCodeCommand, RequestOtpCodeResponse>, RequestOtpCodeHandler>();
        services.AddScoped<ICommandHandler<RequestEmailConfirmationCommand, RequestEmailConfirmationResponse>, RequestEmailConfirmationHandler>();
        services.AddScoped<ICommandHandler<ConfirmEmailCommand, ConfirmEmailResponse>, ConfirmEmailHandler>();
        services.AddScoped<ICommandHandler<RequestPhoneNumberCodeCommand, RequestPhoneNumberCodeResponse>, RequestPhoneNumberCodeHandler>();
        services.AddScoped<ICommandHandler<AddPhoneNumberCommand, AddPhoneNumberResponse>, AddPhoneNumberHandler>();

        AddAccountLifecycle(services);

        services.AddScoped<IMeReader, EfMeReader>();
        services.AddScoped<IQueryHandler<GetMeQuery, MeReadModel>, GetMeHandler>();

        services.AddScoped<IListActiveCountriesReader, EfListActiveCountriesReader>();
        services.AddScoped<IQueryHandler<ListActiveCountriesQuery, IReadOnlyList<CountryReadModel>>, ListActiveCountriesHandler>();
        services.AddScoped<IQueryHandler<NormalizePhoneNumberQuery, PhoneNumberReadModel>, NormalizePhoneNumberHandler>();
        services.AddScoped<ICommandHandler<ChangeCountryDefaultLanguageCommand, ChangeCountryDefaultLanguageResponse>, ChangeCountryDefaultLanguageHandler>();

        return services;
    }

    /// <summary>UC-010 supprimer, UC-011 effacer, UC-013 lier Google, UC-007b changer de pays.</summary>
    private static void AddAccountLifecycle(IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<RequestAccountDeletionCodeCommand, RequestAccountDeletionCodeResponse>, RequestAccountDeletionCodeHandler>();
        services.AddScoped<ICommandHandler<DeleteAccountCommand, DeleteAccountResponse>, DeleteAccountHandler>();
        services.AddScoped<ICommandHandler<DeleteAccountWithGoogleCommand, DeleteAccountWithGoogleResponse>, DeleteAccountWithGoogleHandler>();
        services.AddScoped<ICommandHandler<LinkGoogleCommand, LinkGoogleResponse>, LinkGoogleHandler>();
        services.AddScoped<ICommandHandler<PurgeDeletedAccountCommand, PurgeDeletedAccountResponse>, PurgeDeletedAccountHandler>();
        services.AddScoped<ICommandHandler<ChangeCountryCommand, ChangeCountryResponse>, ChangeCountryHandler>();

        // UC-070, UC-071 : commandes de l'exploitant, sans route.
        services.AddScoped<ICommandHandler<GrantAdminRoleCommand, GrantAdminRoleResponse>, GrantAdminRoleHandler>();
        services.AddScoped<ICommandHandler<RevokeAdminRoleCommand, RevokeAdminRoleResponse>, RevokeAdminRoleHandler>();

        services.AddScoped<IAccountAccessReader, SqlAccountAccessReader>();
        services.AddScoped<IQueryHandler<GetAccountAccessQuery, AccountAccessReadModel>, GetAccountAccessHandler>();

        services.AddOptions<AccountPurgeOptions>().BindConfiguration(AccountPurgeOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<AccountPurger>();
        services.AddHostedService<AccountPurgeService>();
    }

    /// <summary>UC-111 : l'envoi des codes, choisi par la configuration, et le budget d'envoi par pays.</summary>
    private static void AddOtpSending(IServiceCollection services)
    {
        WhatsAppOtpSender.AddClient(services);
        services.AddSingleton<SmtpOtpSender>();
        services.AddSingleton<WhatsAppOtpSender>();
        services.AddSingleton<ClosedOtpSender>();
        services.AddSingleton<IOtpSender>(provider => provider.GetRequiredService<IOptions<OtpOptions>>().Value.Sender switch
        {
            OtpOptions.WhatsAppSender => provider.GetRequiredService<WhatsAppOtpSender>(),
            OtpOptions.ClosedSender => provider.GetRequiredService<ClosedOtpSender>(),
            _ => provider.GetRequiredService<SmtpOtpSender>(),
        });
        services.AddSingleton<IOtpBudgetAlerts, LogOtpBudgetAlerts>();
        services.AddScoped<OtpSendBudget>();
        services.AddScoped<OtpCodeDelivery>();
        services.AddScoped<ICommandHandler<IssueSignInCodeCommand, IssuedOtpCode>, IssueSignInCodeHandler>();
        services.AddScoped<ICommandHandler<IssuePhoneNumberCodeCommand, IssuedOtpCode>, IssuePhoneNumberCodeHandler>();
        services.AddScoped<ICommandHandler<IssueAccountDeletionCodeCommand, IssuedOtpCode>, IssueAccountDeletionCodeHandler>();
        services.AddScoped<ICommandHandler<WithdrawOtpCodeCommand, WithdrawOtpCodeResponse>, WithdrawOtpCodeHandler>();
    }

    private static void AddGoogle(IServiceCollection services)
    {
        services.AddOptions<GoogleOptions>().BindConfiguration(GoogleOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IValidateOptions<GoogleOptions>, GoogleOptionsValidator>();

        // Un code d'autorisation Google ne sert qu'une fois : aucun nouvel essai sur le POST d'échange.
        services.AddHttpClient<GoogleOAuthIdentityProvider>()
            .AddStandardResilienceHandler(resilience =>
            {
                resilience.Retry.DisableForUnsafeHttpMethods();
                resilience.AttemptTimeout.Timeout = TimeSpan.FromSeconds(8);
                resilience.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
                resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
            });
        services.AddHttpClient("google-keys");
        services.AddSingleton<IConfigurationManager<OpenIdConnectConfiguration>>(provider =>
            new ConfigurationManager<OpenIdConnectConfiguration>(
                GoogleOAuthIdentityProvider.DiscoveryEndpoint,
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever(provider.GetRequiredService<IHttpClientFactory>().CreateClient("google-keys")) { RequireHttps = true }));
        services.AddScoped<IGoogleIdentityProvider>(provider =>
            provider.GetRequiredService<IOptions<GoogleOptions>>().Value.HasCredentials
                ? provider.GetRequiredService<GoogleOAuthIdentityProvider>()
                : ActivatorUtilities.CreateInstance<FakeGoogleIdentityProvider>(provider));
    }
}