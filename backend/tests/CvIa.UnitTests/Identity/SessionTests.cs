using CvIa.Domain.Identity;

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
}