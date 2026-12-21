using CvIa.Application.Identity.Commands.SignInWithGoogle;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Builders;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

public sealed class SignInWithGoogleTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Start);
    private readonly ConfigurableGoogleIdentityProvider _google = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemorySessionRepository _sessions = new();
    private readonly FakeRefreshTokenGenerator _refreshTokens = new();
    private readonly SequentialIdGenerator _ids = new();
    private ICountryRepository _countries = new InMemoryCountryRepository(ACountry.Cameroon().Build());

    [Fact]
    public async Task S4_a_first_google_sign_in_creates_an_account_without_a_number_and_opens_a_session()
    {
        var response = await Handle();

        var user = Assert.Single(_users.Saved);
        Assert.Null(user.PhoneNumber);
        Assert.Equal(new UserEmail("awa@gmail.com", Start), user.Email);
        Assert.Equal(new GoogleLink("google-sub-1", Start), user.Google);
        Assert.Equal(("CM", UiLanguage.En), (user.CountryCode, user.Language));
        Assert.Equal(new UserRegistration("2026-12-20", Start, "AWA123"), user.Registration);
        Assert.Equal(user.Id, response.UserId);
        Assert.Equal(user.Id, Assert.Single(_sessions.Saved).UserId);
        Assert.Equal($"access-{user.Id}", response.AccessToken);
        Assert.Equal(Start.AddMinutes(15), response.AccessTokenExpiresAt);
        Assert.Equal(Start.AddDays(30), response.RefreshTokenExpiresAt);
        Assert.Equal(("the-code", "the-verifier"), Assert.Single(_google.Exchanges));
    }

    [Fact]
    public async Task R9_only_UserRegistered_by_google_is_emitted_never_PhoneNumberVerified()
    {
        await Handle();

        var registered = Assert.IsType<UserRegistered>(Assert.Single(_users.Events));
        Assert.Equal("google", registered.SignUpMethod);
    }

    [Fact]
    public async Task S5_a_returning_google_user_gets_a_new_session_and_the_country_language_and_referral_of_the_request_are_ignored()
    {
        await Handle();
        _users.Events.Clear();

        var response = await Handle(command => command with { CountryCode = "SN", UiLanguage = "fr", ReferralCode = "OTHER" });

        Assert.Single(_users.Saved);
        Assert.Empty(_users.Events);
        Assert.Equal(_users.Saved[0].Id, response.UserId);
        Assert.Equal(2, _sessions.Saved.Count);
        Assert.Equal(("CM", UiLanguage.En), (_users.Saved[0].CountryCode, _users.Saved[0].Language));
    }

    [Fact]
    public async Task S5_a_returning_user_is_not_asked_for_the_terms_nor_an_open_country()
    {
        await Handle();
        _countries = new InMemoryCountryRepository(ACountry.Cameroon().Inactive().Build());

        var response = await Handle(command => command with { TermsVersion = "1999-01-01" });

        Assert.Equal(_users.Saved[0].Id, response.UserId);
    }

    [Fact]
    public async Task S6_an_email_already_used_by_another_account_is_refused_and_nothing_is_created()
    {
        _users.Seed(User.RegisterWithPhone(
            _ids.NewId(), PhoneNumber.FromE164("+237612345678"), PhoneNumberFingerprint.FromBytes(new byte[32]), "CM", UiLanguage.Fr,
            Consent.Give("2026-12-20", "2026-12-20", Start), null, Start));
        _users.Seed(User.RegisterWithGoogle(
            _ids.NewId(), new GoogleIdentity("someone-else", "awa@gmail.com", true), "CM", UiLanguage.Fr, Consent.Give("2026-12-20", "2026-12-20", Start), null, Start));

        var refusal = await Assert.ThrowsAsync<EmailAlreadyUsed>(() => Handle());

        Assert.Equal("EMAIL_ALREADY_USED", refusal.Code);
        Assert.Equal(2, _users.Saved.Count);
        Assert.Empty(_sessions.Saved);
    }

    [Fact]
    public async Task The_email_is_compared_in_lowercase()
    {
        _users.Seed(User.RegisterWithGoogle(
            _ids.NewId(), new GoogleIdentity("someone-else", "awa@gmail.com", true), "CM", UiLanguage.Fr, Consent.Give("2026-12-20", "2026-12-20", Start), null, Start));
        _google.Identity = new GoogleIdentity("google-sub-1", " Awa@GMAIL.com ", true);

        await Assert.ThrowsAsync<EmailAlreadyUsed>(() => Handle());
    }

    [Fact]
    public async Task R7_an_email_google_did_not_verify_creates_nothing()
    {
        _google.Identity = new GoogleIdentity("google-sub-1", "awa@gmail.com", EmailIsVerified: false);

        var refusal = await Assert.ThrowsAsync<GoogleEmailNotVerified>(() => Handle());

        Assert.Equal("GOOGLE_EMAIL_NOT_VERIFIED", refusal.Code);
        Assert.Empty(_users.Saved);
        Assert.Empty(_sessions.Saved);
    }

    [Theory]
    [InlineData("1999-01-01")]
    [InlineData("")]
    public async Task R2_a_terms_version_that_is_not_the_current_one_refuses_the_creation(string termsVersion)
    {
        await Assert.ThrowsAsync<TermsNotAccepted>(() => Handle(command => command with { TermsVersion = termsVersion }));

        Assert.Empty(_users.Saved);
    }

    [Fact]
    public async Task R3_a_country_closed_since_the_start_refuses_the_creation()
    {
        _countries = new InMemoryCountryRepository(ACountry.Cameroon().Inactive().Build());

        await Assert.ThrowsAsync<CountryNotAvailable>(() => Handle());

        Assert.Empty(_users.Saved);
    }

    [Fact]
    public async Task R3_an_unknown_country_is_treated_as_not_available()
    {
        await Assert.ThrowsAsync<CountryNotAvailable>(() => Handle(command => command with { CountryCode = "ZZ" }));
    }

    [Fact]
    public async Task S2_when_google_is_down_nothing_is_created_and_the_refusal_is_GOOGLE_UNAVAILABLE()
    {
        _google.IsDown = true;

        var refusal = await Assert.ThrowsAsync<GoogleSignInUnavailable>(() => Handle());

        Assert.Equal("GOOGLE_UNAVAILABLE", refusal.Code);
        Assert.Empty(_users.Saved);
        Assert.Empty(_sessions.Saved);
    }

    private Task<SignInWithGoogleResponse> Handle(Func<SignInWithGoogleCommand, SignInWithGoogleCommand>? change = null)
    {
        var command = new SignInWithGoogleCommand("the-code", "the-verifier", "CM", "en", "2026-12-20", "AWA123");
        return new SignInWithGoogleHandler(
                _google, _countries, _users, _sessions, _refreshTokens, new FakeAccessTokenIssuer(), _ids, _time,
                new ConsentPolicy("2026-12-20"), new SessionPolicy(TimeSpan.FromDays(30), TimeSpan.FromSeconds(60)))
            .Handle(change is null ? command : change(command), TestContext.Current.CancellationToken);
    }
}