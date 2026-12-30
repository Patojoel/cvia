using CvIa.Application.Identity.Commands.IssueAccountDeletionCode;
using CvIa.Application.Identity.Commands.IssuePhoneNumberCode;
using CvIa.Application.Identity.Commands.IssueSignInCode;
using CvIa.Application.Identity.Commands.RequestAccountDeletionCode;
using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Application.Identity.Commands.WithdrawOtpCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.Builders;

/// <summary>Les trois demandes de code, câblées comme dans l'API : étape d'écriture, envoi, retrait.</summary>
internal sealed class OtpRequests(
    ICountryRepository countries, IOneTimeCodeRepository codes, IUserRepository users, IOtpSender sender, IIdGenerator ids, TimeProvider clock,
    OtpPolicy? policy = null, IOtpBudgetAlerts? alerts = null)
{
    private readonly OtpPolicy _policy = policy ?? AnOtpPolicy.Default();
    private readonly FakeIdentityHasher _hasher = new();
    private readonly FixedOneTimeCodeGenerator _generator = new();
    private readonly ConsentPolicy _consent = new("2026-12-20");

    private OtpSendBudget Budget => new(codes, alerts ?? new RecordingOtpBudgetAlerts(), _policy);

    public Task<RequestOtpCodeResponse> Handle(RequestOtpCodeCommand command) =>
        new RequestOtpCodeHandler(Delivery(new HandlersCommandDispatcher().Register(
                new IssueSignInCodeHandler(countries, codes, _hasher, _generator, Budget, ids, clock, _policy, _consent))))
            .Handle(command, TestContext.Current.CancellationToken);

    public Task<RequestPhoneNumberCodeResponse> Handle(RequestPhoneNumberCodeCommand command) =>
        new RequestPhoneNumberCodeHandler(Delivery(new HandlersCommandDispatcher().Register(
                new IssuePhoneNumberCodeHandler(users, countries, codes, _hasher, _generator, Budget, ids, clock, _policy, _consent))))
            .Handle(command, TestContext.Current.CancellationToken);

    public Task<RequestAccountDeletionCodeResponse> Handle(RequestAccountDeletionCodeCommand command) =>
        new RequestAccountDeletionCodeHandler(Delivery(new HandlersCommandDispatcher().Register(
                new IssueAccountDeletionCodeHandler(users, countries, codes, _hasher, _generator, Budget, ids, clock, _policy, _consent))))
            .Handle(command, TestContext.Current.CancellationToken);

    private OtpCodeDelivery Delivery(HandlersCommandDispatcher commands) =>
        new(commands.Register(new WithdrawOtpCodeHandler(codes)), sender);
}