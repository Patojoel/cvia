using CvIa.Application.Identity.Commands.SignInWithOtp;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

public sealed class SignInWithOtpTests
{
    private const string PhoneText = "+237612345678";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Device = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly FakeTimeProvider _time = new(Start);
    private readonly FakeIdentityHasher _hasher = new();
    private readonly InMemoryOneTimeCodeRepository _codes = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemorySessionRepository _sessions = new();
    private readonly SequentialIdGenerator _ids = new();

    [Fact]
    public async Task S7_the_right_code_creates_the_account_opens_a_session_and_returns_both_tokens()
    {
        SendCode("123456");

        var response = await Handle("123456");

        var user = Assert.Single(_users.Saved);
        Assert.Equal(PhoneNumber.FromE164(PhoneText), user.PhoneNumber);
        Assert.Equal(new UserRegistration("2026-12-20", Start, "AWA123"), user.Registration);
        Assert.Equal(user.Id, response.UserId);
        Assert.Equal("fr", response.UiLanguage);
        var session = Assert.Single(_sessions.Saved);
        Assert.Equal(user.Id, session.UserId);
        Assert.Equal(_refreshTokens.Hash(response.RefreshToken), Assert.Single(session.NewTokens).Hash);
        Assert.Equal(Start.AddMinutes(15), response.AccessTokenExpiresAt);
        Assert.Equal(Start.AddDays(30), response.RefreshTokenExpiresAt);
        Assert.Equal(2, _users.Events.Count);
    }

    [Fact]
    public async Task S9_a_returning_user_gets_a_new_session_and_nothing_else_is_created_or_emitted()
    {
        SendCode("123456");
        var existing = User.Restore(Guid.CreateVersion7(), "CM", UiLanguage.En, PhoneNumber.FromE164(PhoneText), version: 0);
        _users.Seed(existing);

        var response = await Handle("123456");

        Assert.Single(_users.Saved);
        Assert.Empty(_users.Events);
        Assert.Equal(existing.Id, response.UserId);
        Assert.Equal("en", response.UiLanguage);
        Assert.Equal(existing.Id, Assert.Single(_sessions.Saved).UserId);
    }

    [Fact]
    public async Task R1_a_wrong_code_saves_the_rejection_before_refusing_and_creates_nothing()
    {
        var code = SendCode("123456");

        var refusal = await Assert.ThrowsAsync<OtpInvalid>(() => Handle("000000"));

        Assert.Equal(2, refusal.RemainingAttempts);
        Assert.Equal(VerificationOutcome.Rejected, Assert.Single(_codes.VerificationsOf(code)).Outcome);
        Assert.Empty(_users.Saved);
        Assert.Empty(_sessions.Saved);
    }

    [Fact]
    public async Task R4_a_number_without_any_code_is_refused_as_expired()
    {
        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456"));

        Assert.Empty(_sessions.Saved);
    }

    [Fact]
    public async Task R4_an_expired_code_creates_nothing_and_records_nothing()
    {
        var code = SendCode("123456");
        _time.Advance(TimeSpan.FromSeconds(300));

        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456"));

        Assert.Empty(_codes.VerificationsOf(code));
        Assert.Empty(_users.Saved);
    }

    [Fact]
    public async Task R12_a_visitor_without_the_device_that_asked_for_the_code_is_told_it_expired_and_nothing_is_recorded()
    {
        var code = SendCode("123456");

        await Assert.ThrowsAsync<OtpExpired>(() => Handle("123456", noDevice: true));

        Assert.Empty(_codes.VerificationsOf(code));
        Assert.Empty(_users.Saved);
    }

    // --- Mise en place ---

    private readonly FakeRefreshTokenGenerator _refreshTokens = new();

    private Guid SendCode(string code)
    {
        var phone = PhoneNumber.FromE164(PhoneText);
        var fingerprint = _hasher.Fingerprint(phone);
        var sent = OneTimeCodeIssuance.Issue(
            new OneTimeCodeHistory([], []),
            AnOtpPolicy.Default(),
            Start,
            new NewOneTimeCode(
                _ids.NewId(), fingerprint, new DeviceId(Device), _hasher.HashCode(fingerprint, code),
                new OneTimeCodeContext("CM", OtpChannel.Sms, UiLanguage.Fr, "2026-12-20")));
        _codes.Save(sent, CancellationToken.None);
        return sent.Id;
    }

    private Task<SignInWithOtpResponse> Handle(string code, bool noDevice = false) =>
        new SignInWithOtpHandler(
            _codes, _users, _sessions, _hasher, _refreshTokens, new FakeAccessTokenIssuer(), _ids, _time,
            AnOtpPolicy.Default(), new SessionPolicy(TimeSpan.FromDays(30), TimeSpan.FromSeconds(60)))
            .Handle(new SignInWithOtpCommand(PhoneText, code, "AWA123", noDevice ? null : Device), CancellationToken.None);
}