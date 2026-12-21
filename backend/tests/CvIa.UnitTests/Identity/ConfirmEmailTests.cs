using CvIa.Application.Identity.Commands.ConfirmEmail;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Identity;

/// <summary>UC-009 : confirmer son e-mail par le lien.</summary>
public sealed class ConfirmEmailTests
{
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly Guid OtherId = Guid.Parse("0193d5a0-0000-7000-8000-000000000002");
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryUserRepository _users = new();
    private readonly FakeIdentityHasher _hasher = new();
    private readonly FakeTimeProvider _clock = new(Now);

    [Fact]
    public async Task C4_the_link_verifies_the_address_and_is_used_up()
    {
        SeedPending(UserId, "awa@mail.cm", "token-1");

        var response = await Handle("token-1");

        Assert.Equal(new ConfirmEmailResponse(UserId, "awa@mail.cm"), response);
        var saved = Assert.Single(_users.Saved);
        Assert.Equal(new UserEmail("awa@mail.cm", Now), saved.Email);
        Assert.Null(saved.EmailConfirmation);
        await Assert.ThrowsAsync<EmailLinkInvalid>(() => Handle("token-1"));
    }

    [Fact]
    public async Task C2_an_unknown_token_is_invalid()
    {
        SeedPending(UserId, "awa@mail.cm", "token-1");

        var refusal = await Assert.ThrowsAsync<EmailLinkInvalid>(() => Handle("token-9"));

        Assert.Equal("EMAIL_LINK_INVALID", refusal.Code);
    }

    [Fact]
    public async Task C2_a_link_after_24_hours_is_expired_and_the_address_stays_unverified()
    {
        SeedPending(UserId, "awa@mail.cm", "token-1");
        _clock.Advance(TimeSpan.FromHours(24) + TimeSpan.FromSeconds(1));

        await Assert.ThrowsAsync<EmailLinkExpired>(() => Handle("token-1"));

        Assert.Null(Assert.Single(_users.Saved).Email!.VerifiedAt);
    }

    [Fact]
    public async Task C3_an_address_verified_elsewhere_in_the_meantime_is_refused()
    {
        SeedPending(UserId, "awa@mail.cm", "token-1");
        _users.Seed(User.Restore(OtherId, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237699999999"), 0, new UserEmail("awa@mail.cm", Now.AddMinutes(-1))));

        await Assert.ThrowsAsync<EmailTaken>(() => Handle("token-1"));

        Assert.Null(_users.Saved.Single(u => u.Id == UserId).Email!.VerifiedAt);
    }

    private void SeedPending(Guid id, string address, string token) =>
        _users.Seed(User.Restore(
            id, "CM", UiLanguage.Fr, PhoneNumber.FromE164("+237612345678"), 0,
            new UserEmail(address, null),
            new EmailConfirmation(_hasher.HashEmailToken(token), Now, Now.AddHours(24))));

    private Task<ConfirmEmailResponse> Handle(string token) =>
        new ConfirmEmailHandler(_users, _hasher, _clock).Handle(new ConfirmEmailCommand(token), CancellationToken.None);
}