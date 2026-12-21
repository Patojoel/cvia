using CvIa.Application.Billing.Commands.GrantWelcomeBonus;
using CvIa.Domain.Billing;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-020 : un numéro vérifié reçoit, une fois pour toujours, les crédits de bienvenue du pays du compte.</summary>
public sealed class GrantWelcomeBonusTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly byte[] Fingerprint = [.. Enumerable.Repeat((byte)7, 32)];

    private readonly InMemoryCreditAccountRepository _accounts = new();
    private readonly InMemoryWelcomeBonusGrants _grants = new();
    private readonly InMemoryWelcomeBonusSettings _settings = new InMemoryWelcomeBonusSettings().With("CM", 5);

    private Task<GrantWelcomeBonusResponse> Handle(string countryCode = "CM") =>
        new GrantWelcomeBonusHandler(_accounts, _grants, _settings, new SequentialIdGenerator(), new FakeTimeProvider(Now))
            .Handle(new GrantWelcomeBonusCommand(UserId, Fingerprint, countryCode), CancellationToken.None);

    [Fact]
    public async Task S1_R3_R4_a_number_never_credited_gives_the_country_credits_with_their_expiry()
    {
        var response = await Handle();

        Assert.Equal(new GrantWelcomeBonusResponse(UserId, 5, IsGranted: true), response);
        Assert.Equal(5, _accounts.BalanceOf(UserId));
        var entry = Assert.Single(_accounts.Entries);
        Assert.Equal(CreditEntryKind.WelcomeBonus, entry.Kind);
        Assert.Equal(Now.AddDays(90), entry.ExpiresAt);
        Assert.Equal(Now, _grants.Grants[Convert.ToBase64String(Fingerprint)]);
    }

    [Fact]
    public async Task S2_an_account_that_already_has_credits_keeps_them_and_receives_the_welcome_credits()
    {
        _accounts.Seed(UserId, 3);

        await Handle();

        Assert.Equal(8, _accounts.BalanceOf(UserId));
    }

    [Fact]
    public async Task S3_R1_a_number_already_credited_receives_nothing()
    {
        _grants.Seed(Fingerprint, Now.AddDays(-10));

        var response = await Handle();

        Assert.Equal(new GrantWelcomeBonusResponse(UserId, 0, IsGranted: false), response);
        Assert.Empty(_accounts.Entries);
        Assert.Equal(0, _accounts.BalanceOf(UserId));
    }

    [Theory]
    [InlineData("SN")]
    [InlineData("GH")]
    public async Task R3_a_country_without_welcome_credits_gives_nothing_and_keeps_the_number_free(string countryCode)
    {
        _settings.With("SN", 0);

        var response = await Handle(countryCode);

        Assert.False(response.IsGranted);
        Assert.Empty(_accounts.Entries);
        Assert.Empty(_grants.Grants);
    }

    [Fact]
    public async Task R3_the_amount_is_the_one_set_for_the_country_of_the_account()
    {
        _settings.With("CM", 3);

        var response = await Handle();

        Assert.Equal(3, response.GrantedCredits);
        Assert.Equal(3, _accounts.BalanceOf(UserId));
    }
}