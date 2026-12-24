using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Identity;

public sealed class GetMeTests
{
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    [Fact]
    public async Task The_profile_of_the_asked_user_is_returned_as_read()
    {
        var profile = new MeReadModel(UserId, "CM", "fr", "+237612345678", null, false, false, false);

        var found = await new GetMeHandler(new FakeMeReader(profile)).Handle(new GetMeQuery(UserId), CancellationToken.None);

        Assert.Equal(profile, found);
    }

    [Fact]
    public async Task An_account_that_no_longer_exists_is_a_not_found_error()
    {
        await Assert.ThrowsAsync<UserNotFound>(() =>
            new GetMeHandler(new FakeMeReader(null)).Handle(new GetMeQuery(UserId), CancellationToken.None));
    }

    private sealed class FakeMeReader(MeReadModel? profile) : IMeReader
    {
        public Task<MeReadModel?> Find(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(profile is not null && profile.Id == userId ? profile : null);
    }
}