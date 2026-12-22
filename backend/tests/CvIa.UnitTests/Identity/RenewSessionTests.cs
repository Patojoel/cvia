using CvIa.Application.Identity.Commands.RenewSession;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

public sealed class RenewSessionTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly SessionPolicy Policy = new(TimeSpan.FromDays(30), TimeSpan.FromSeconds(60));

    private readonly FakeTimeProvider _time = new(Start);
    private readonly InMemorySessionRepository _sessions = new();
    private readonly FakeRefreshTokenGenerator _refreshTokens = new();
    private readonly SequentialIdGenerator _ids = new();
    private readonly InMemoryUserRepository _users = new();

    [Fact]
    public async Task S1_a_valid_token_gives_a_new_access_and_a_new_refresh_token_for_the_same_user()
    {
        var (userId, token) = await OpenSession();
        _time.Advance(TimeSpan.FromMinutes(20));

        var response = await Renew(token);

        Assert.Equal($"access-{userId}", response.AccessToken);
        Assert.Equal(_time.GetUtcNow().AddMinutes(15), response.AccessTokenExpiresAt);
        Assert.NotEqual(token, response.RefreshToken);
        Assert.Equal(_time.GetUtcNow().AddDays(30), response.RefreshTokenExpiresAt);
        Assert.Equal(_refreshTokens.Hash(response.RefreshToken), _sessions.Saved[^1].NewTokens.Single().Hash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task A_missing_cookie_is_SESSION_INVALID(string? token)
    {
        var refusal = await Assert.ThrowsAsync<SessionInvalid>(() => Renew(token));

        Assert.Equal("SESSION_INVALID", refusal.Code);
    }

    [Fact]
    public async Task An_unknown_token_is_SESSION_INVALID_and_nothing_is_written()
    {
        await OpenSession();

        await Assert.ThrowsAsync<SessionInvalid>(() => Renew("refresh-inconnu"));

        Assert.Single(_sessions.Saved);
    }

    [Fact]
    public async Task S4_a_token_is_refused_after_30_days_and_accepted_one_minute_before()
    {
        var (_, token) = await OpenSession();
        _time.Advance(TimeSpan.FromDays(30) - TimeSpan.FromMinutes(1));
        var renewed = await Renew(token);

        _time.Advance(TimeSpan.FromDays(30));

        await Assert.ThrowsAsync<SessionExpired>(() => Renew(renewed.RefreshToken));
    }

    [Fact]
    public async Task S6_replaying_a_token_after_the_grace_saves_the_revocation_and_then_the_newest_token_is_refused_too()
    {
        var (_, token) = await OpenSession();
        _time.Advance(TimeSpan.FromHours(1));
        var renewed = await Renew(token);
        _time.Advance(TimeSpan.FromSeconds(61));

        var refusal = await Assert.ThrowsAsync<RefreshTokenReused>(() => Renew(token));
        await Assert.ThrowsAsync<SessionEnded>(() => Renew(renewed.RefreshToken));

        Assert.Equal("SESSION_REVOKED", refusal.Code);
        Assert.Equal(["opened", "renewed", "revoked"], _sessions.StepsOf(_sessions.Saved[0].Id));
    }

    [Fact]
    public async Task R5_the_same_token_sent_twice_within_the_grace_renews_twice_without_logging_out()
    {
        var (_, token) = await OpenSession();
        _time.Advance(TimeSpan.FromHours(1));
        await Renew(token);
        _time.Advance(TimeSpan.FromSeconds(59));

        var second = await Renew(token);

        Assert.NotEmpty(second.RefreshToken);
        Assert.Equal(["opened", "renewed", "renewed"], _sessions.StepsOf(_sessions.Saved[0].Id));
    }

    [Fact]
    public async Task R7_renewing_one_session_leaves_the_other_sessions_of_the_account_untouched()
    {
        var (userId, first) = await OpenSession();
        var (_, other) = await OpenSession(userId);
        _time.Advance(TimeSpan.FromHours(1));

        await Renew(first);

        Assert.Equal(["opened"], _sessions.StepsOf(_sessions.Saved[1].Id));
        await Renew(other);
    }

    [Fact]
    public async Task UC010_R5_an_account_being_deleted_cannot_renew_and_its_session_is_revoked()
    {
        var userId = _ids.NewId();
        _users.Seed(User.Restore(userId, "CM", UiLanguage.Fr, null, version: 0, deletion: new UserDeletion(Start, "sms")));
        var (_, token) = await OpenSession(userId);

        var refusal = await Assert.ThrowsAsync<SessionClosedByDeletion>(() => Renew(token));

        Assert.Equal("ACCOUNT_DELETION_PENDING", refusal.Code);
        Assert.Equal("revoked", Assert.Single(_sessions.Saved[^1].NewSteps).Step);
    }

    private async Task<(Guid UserId, string Token)> OpenSession(Guid? userId = null)
    {
        var user = userId ?? _ids.NewId();
        if (userId is null)
        {
            _users.Seed(User.Restore(user, "CM", UiLanguage.Fr, null, version: 0));
        }

        var token = _refreshTokens.New();
        await _sessions.Save(Session.Open(_ids.NewId(), user, _ids.NewId(), token.Hash, _time.GetUtcNow(), Policy), CancellationToken.None);
        return (user, token.Value);
    }

    private Task<RenewSessionResponse> Renew(string? token) =>
        new RenewSessionHandler(_sessions, _users, _refreshTokens, new FakeAccessTokenIssuer(), _ids, _time, Policy)
            .Handle(new RenewSessionCommand(token), TestContext.Current.CancellationToken);
}