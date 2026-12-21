using CvIa.Application.Billing.Commands.GrantWelcomeBonus;
using CvIa.Application.Billing.Subscribers;
using CvIa.Domain.Identity;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-020 R7 : « numéro vérifié » déclenche l'offre des crédits de bienvenue, sans rien demander à l'utilisateur.</summary>
public sealed class WhenPhoneNumberVerifiedTests
{
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly byte[] Fingerprint = [.. Enumerable.Repeat((byte)7, 32)];

    [Fact]
    public async Task R7_a_verified_number_asks_for_the_welcome_credits_of_the_account_country()
    {
        var dispatcher = new RecordingCommandDispatcher { Answer = _ => new GrantWelcomeBonusResponse(UserId, 5, IsGranted: true) };
        var consumer = new WhenPhoneNumberVerified(dispatcher);

        await consumer.Handle(
            new PhoneNumberVerified(UserId, Convert.ToBase64String(Fingerprint), "CM", DateTimeOffset.UnixEpoch),
            CancellationToken.None);

        var command = Assert.IsType<GrantWelcomeBonusCommand>(Assert.Single(dispatcher.Sent));
        Assert.Equal(UserId, command.UserId);
        Assert.Equal(Fingerprint, command.PhoneNumberFingerprint);
        Assert.Equal("CM", command.CountryCode);
    }

    [Fact]
    public void R5_the_consumer_name_is_a_stable_key_of_processed_events()
    {
        Assert.Equal("billing.grant_welcome_bonus", new WhenPhoneNumberVerified(new RecordingCommandDispatcher()).Name);
    }
}