using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.UnitTests.Identity;

public sealed class SessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly SessionPolicy Policy = new(TimeSpan.FromDays(30), TimeSpan.FromSeconds(60));

    [Fact]
    public void Open_records_the_opened_step_and_a_first_refresh_token_that_expires_in_30_days()
    {
        var userId = Guid.CreateVersion7();
        var stateId = Guid.CreateVersion7();
        byte[] hash = [1, 2, 3];

        var snapshot = Session.Open(Guid.CreateVersion7(), userId, stateId, hash, Now, Policy).ToSnapshot();

        Assert.Equal(userId, snapshot.UserId);
        Assert.Equal(new SessionStep(stateId, "opened", Now), Assert.Single(snapshot.NewSteps));
        var token = Assert.Single(snapshot.NewTokens);
        Assert.Equal(stateId, token.StateId);
        Assert.Equal(hash, token.Hash);
        Assert.Equal(Now, token.IssuedAt);
        Assert.Equal(Now.AddDays(30), token.ExpiresAt);
    }

    [Fact]
    public void Open_requires_a_user()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Session.Open(Guid.CreateVersion7(), Guid.Empty, Guid.CreateVersion7(), [1], Now, Policy));
    }

    private static readonly byte[] First = [1];
    private static readonly byte[] Second = [2];
    private static readonly byte[] Third = [3];

    private static Session Opened() => Session.Open(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), First, Now, Policy);

    private static IReadOnlyList<string> StepsOf(Session session) => [.. session.ToSnapshot().NewSteps.Select(s => s.Step)];

    // --- UC-005 : renouvellement ---

    [Fact]
    public void R2_renewing_with_the_latest_token_issues_a_new_token_valid_30_days_from_the_renewal()
    {
        var session = Opened();
        var later = Now.AddDays(10);
        var stateId = Guid.CreateVersion7();

        var issued = session.Renew(First, stateId, Second, later, Policy);

        Assert.Equal(new RefreshToken(stateId, Second, later, later.AddDays(30)), issued);
        Assert.Equal(["opened", "renewed"], StepsOf(session));
        Assert.Equal(Second, session.ToSnapshot().NewTokens[^1].Hash);
    }

    [Fact]
    public void R2_the_latest_token_is_accepted_one_minute_before_30_days_and_refused_at_exactly_30_days()
    {
        var accepted = Opened();
        accepted.Renew(First, Guid.CreateVersion7(), Second, Now.AddDays(30).AddMinutes(-1), Policy);

        var refused = Opened();
        Assert.Throws<SessionExpired>(() => refused.Renew(First, Guid.CreateVersion7(), Second, Now.AddDays(30), Policy));
        Assert.Equal(["opened"], StepsOf(refused));
    }

    [Fact]
    public void R1_a_session_that_was_logged_out_is_never_renewed()
    {
        var session = Opened();
        session.LogOut(Guid.CreateVersion7(), Now.AddMinutes(1));

        Assert.Throws<SessionEnded>(() => session.Renew(First, Guid.CreateVersion7(), Second, Now.AddMinutes(2), Policy));
    }

    [Fact]
    public void R5_the_previous_token_still_works_59_seconds_after_the_latest_was_issued()
    {
        var session = Opened();
        var renewedAt = Now.AddHours(1);
        session.Renew(First, Guid.CreateVersion7(), Second, renewedAt, Policy);

        var issued = session.Renew(First, Guid.CreateVersion7(), Third, renewedAt.AddSeconds(59), Policy);

        Assert.Equal(Third, issued.Hash);
        Assert.Equal(["opened", "renewed", "renewed"], StepsOf(session));
    }

    [Fact]
    public void R4_the_previous_token_replayed_60_seconds_after_the_latest_revokes_the_session_before_refusing()
    {
        var session = Opened();
        var renewedAt = Now.AddHours(1);
        session.Renew(First, Guid.CreateVersion7(), Second, renewedAt, Policy);

        var refusal = Assert.Throws<RefreshTokenReused>(() =>
            session.Renew(First, Guid.CreateVersion7(), Third, renewedAt.AddSeconds(60), Policy));

        Assert.IsAssignableFrom<IRecordedRefusal>(refusal);
        Assert.Equal("SESSION_REVOKED", refusal.Code);
        Assert.Equal(["opened", "renewed", "revoked"], StepsOf(session));
        Assert.Equal(2, session.ToSnapshot().NewTokens.Count);
    }

    [Fact]
    public void R4_after_the_revocation_the_newest_token_is_refused_too()
    {
        var session = Opened();
        session.Renew(First, Guid.CreateVersion7(), Second, Now.AddHours(1), Policy);
        Assert.Throws<RefreshTokenReused>(() => session.Renew(First, Guid.CreateVersion7(), Third, Now.AddHours(2), Policy));

        Assert.Throws<SessionEnded>(() => session.Renew(Second, Guid.CreateVersion7(), Third, Now.AddHours(2), Policy));
    }

    [Fact]
    public void R4_a_token_replaced_twice_ago_is_a_replay_even_inside_the_grace_of_the_latest()
    {
        var session = Opened();
        session.Renew(First, Guid.CreateVersion7(), Second, Now.AddHours(1), Policy);
        session.Renew(Second, Guid.CreateVersion7(), Third, Now.AddHours(2), Policy);

        Assert.Throws<RefreshTokenReused>(() => session.Renew(First, Guid.CreateVersion7(), [4], Now.AddHours(2).AddSeconds(1), Policy));
    }

    [Fact]
    public void A_renewal_restored_from_the_database_follows_the_same_rules()
    {
        var token = new RefreshToken(Guid.CreateVersion7(), Second, Now, Now.AddDays(30));
        var previous = new RefreshToken(Guid.CreateVersion7(), First, Now.AddDays(-1), Now.AddDays(29));
        var id = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();

        var session = Session.Restore(new SessionSnapshot(id, userId, 4, [], []), new SessionHistory(false, [token, previous]));
        session.Renew(Second, Guid.CreateVersion7(), Third, Now.AddDays(1), Policy);

        var snapshot = session.ToSnapshot();
        Assert.Equal((id, userId, 4), (snapshot.Id, snapshot.UserId, snapshot.Version));
        Assert.Equal(["renewed"], StepsOf(session));
        Assert.False(session.IsNew);
    }

    [Fact]
    public void A_restored_session_that_ended_is_not_renewed()
    {
        var token = new RefreshToken(Guid.CreateVersion7(), Second, Now, Now.AddDays(30));
        var session = Session.Restore(new SessionSnapshot(Guid.CreateVersion7(), Guid.CreateVersion7(), 2, [], []), new SessionHistory(true, [token]));

        Assert.Throws<SessionEnded>(() => session.Renew(Second, Guid.CreateVersion7(), Third, Now.AddDays(1), Policy));
    }

    // --- UC-006 : déconnexion ---

    [Fact]
    public void LogOut_records_the_logged_out_step_once_and_a_second_call_changes_nothing()
    {
        var session = Opened();

        var first = session.LogOut(Guid.CreateVersion7(), Now.AddMinutes(1));
        var second = session.LogOut(Guid.CreateVersion7(), Now.AddMinutes(2));

        Assert.True(first);
        Assert.False(second);
        Assert.Equal(["opened", "logged_out"], StepsOf(session));
    }

    [Fact]
    public void LogOut_works_on_an_expired_session()
    {
        var session = Opened();

        Assert.True(session.LogOut(Guid.CreateVersion7(), Now.AddDays(45)));
        Assert.Equal(["opened", "logged_out"], StepsOf(session));
    }

    [Fact]
    public void LogOut_does_nothing_on_a_session_that_was_revoked()
    {
        var token = new RefreshToken(Guid.CreateVersion7(), Second, Now, Now.AddDays(30));
        var session = Session.Restore(new SessionSnapshot(Guid.CreateVersion7(), Guid.CreateVersion7(), 3, [], []), new SessionHistory(true, [token]));

        Assert.False(session.LogOut(Guid.CreateVersion7(), Now.AddDays(1)));
        Assert.Empty(session.ToSnapshot().NewSteps);
    }
}