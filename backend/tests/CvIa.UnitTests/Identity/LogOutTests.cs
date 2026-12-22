using CvIa.Application.Identity.Commands.LogOut;
using CvIa.Application.Identity.Commands.RenewSession;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

public sealed class LogOutTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly SessionPolicy Policy = new(TimeSpan.FromDays(30), TimeSpan.FromSeconds(60));

    private readonly FakeTimeProvider _time = new(Start);
    private readonly InMemorySessionRepository _sessions = new();
    private readonly FakeRefreshTokenGenerator _refreshTokens = new();
    private readonly SequentialIdGenerator _ids = new();
    private readonly InMemoryUserRepository _users = new();

    [Fact]
    public async Task S3_after_logging_out_the_token_can_no_longer_renew()
    {
        var token = await OpenSession();

        var response = await LogOut(token);

        Assert.True(response.IsLoggedOut);
        await Assert.ThrowsAsync<SessionEnded>(() => Renew(token));
    }

    [Fact]
    public async Task S4_logging_out_twice_is_not_an_error_and_writes_one_step()
    {
        var token = await OpenSession();

        var first = await LogOut(token);
        var second = await LogOut(token);

        Assert.True(first.IsLoggedOut);
        Assert.False(second.IsLoggedOut);
        Assert.Equal(["opened", "logged_out"], _sessions.StepsOf(_sessions.Saved[0].Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("refresh-inconnu")]
    public async Task R5_a_missing_or_unknown_token_is_answered_without_any_refusal_and_writes_nothing(string? token)
    {
        await OpenSession();

        var response = await LogOut(token);

        Assert.False(response.IsLoggedOut);
        Assert.Single(_sessions.Saved);
    }

    [Fact]
    public async Task R4_an_expired_session_can_still_log_out()
    {
        var token = await OpenSession();
        _time.Advance(TimeSpan.FromDays(45));

        Assert.True((await LogOut(token)).IsLoggedOut);
    }

    [Fact]
    public async Task R2_logging_out_one_session_does_not_end_the_other_session_of_the_account()
    {
        var first = await OpenSession();
        var second = await OpenSession();

        await LogOut(first);

        Assert.NotEmpty((await Renew(second)).RefreshToken);
    }

    [Fact]
    public async Task A_token_already_replaced_still_ends_its_session()
    {
        var old = await OpenSession();
        _time.Advance(TimeSpan.FromHours(1));
        var renewed = await Renew(old);

        Assert.True((await LogOut(old)).IsLoggedOut);
        await Assert.ThrowsAsync<SessionEnded>(() => Renew(renewed.RefreshToken));
    }

    private async Task<string> OpenSession()
    {
        var token = _refreshTokens.New();
        var userId = _ids.NewId();
        _users.Seed(User.Restore(userId, "CM", UiLanguage.Fr, null, version: 0));
        await _sessions.Save(Session.Open(_ids.NewId(), userId, _ids.NewId(), token.Hash, _time.GetUtcNow(), Policy), CancellationToken.None);
        return token.Value;
    }

    private Task<LogOutResponse> LogOut(string? token) =>
        new LogOutHandler(_sessions, _refreshTokens, _ids, _time).Handle(new LogOutCommand(token), TestContext.Current.CancellationToken);

    private Task<RenewSessionResponse> Renew(string token) =>
        new RenewSessionHandler(_sessions, _users, _refreshTokens, new FakeAccessTokenIssuer(), _ids, _time, Policy)
            .Handle(new RenewSessionCommand(token), TestContext.Current.CancellationToken);
}