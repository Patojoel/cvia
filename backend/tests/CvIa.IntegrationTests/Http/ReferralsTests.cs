using System.Net;
using System.Text.Json;

using CvIa.Infrastructure.Billing.Credits;
using CvIa.Infrastructure.Billing.Payments;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-105 et UC-106 en E2E, avec le simulateur de paiement : partager son code, puis 5 crédits chacun à la première recharge.</summary>
public sealed class ReferralsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly Dictionary<string, string> Simulator = new()
    {
        ["Billing:Payments:EnableSimulator"] = "true",
        ["Billing:Payments:SimulatorWebhookSecret"] = "test-simulator-secret-0123456789abcdef",
        ["Billing:Payments:SimulatorApproveAfterSeconds"] = "5",
        ["Billing:Payments:PollAfterSeconds"] = "1",
    };

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() =>
        _api = await CandidateApi.Start(postgres, new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero), settings: Simulator);

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC106_the_first_top_up_of_a_referred_person_gives_5_credits_to_each_once()
    {
        var referrer = await _api.SignUp();
        var code = await Code(referrer);
        var referred = await _api.SignUp("698765432", code.ToLowerInvariant());
        var joined = Assert.Single((await _api.Read(referrer, "/api/v1/me/referral")).GetProperty("referred").EnumerateArray().ToList());
        Assert.Equal(JsonValueKind.Null, joined.GetProperty("rewardedAt").ValueKind);
        Assert.Equal((5, 5), (await _api.Balance(referrer), await _api.Balance(referred)));

        await TopUp(referred, "698765432", "key-1");

        // 5 de bienvenue, 30 achetés et 5 de parrainage ; 5 de bienvenue et 5 de parrainage.
        Assert.Equal((10, 40), (await _api.Balance(referrer), await _api.Balance(referred)));
        var mine = await _api.Read(referrer, "/api/v1/me/referral");
        Assert.Equal((1, 5, 5), (mine.GetProperty("referredCount").GetInt32(), mine.GetProperty("earnedCredits").GetInt32(), mine.GetProperty("creditsEach").GetInt32()));
        Assert.Equal(5, mine.GetProperty("referred")[0].GetProperty("earnedCredits").GetInt32());
        // Rien qui désigne le filleul.
        Assert.DoesNotContain("698765432", mine.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain((await _api.UserId(referred)).ToString(), mine.GetRawText(), StringComparison.Ordinal);
        var bonus = (await _api.Read(referrer, "/api/v1/me/credits")).GetProperty("entries")[0];
        Assert.Equal("referral_bonus", bonus.GetProperty("kind").GetString());

        await TopUp(referred, "698765432", "key-2");
        Assert.Equal((10, 70), (await _api.Balance(referrer), await _api.Balance(referred)));
    }

    [Fact]
    public async Task UC106_the_bonus_expires_after_90_days_and_the_bought_credits_stay()
    {
        var referrer = await _api.SignUp();
        var referred = await _api.SignUp("698765432", await Code(referrer));
        await TopUp(referred, "698765432", "key-1");

        _api.Time.Advance(TimeSpan.FromDays(91));
        Assert.Equal(4, await _api.Factory.Services.GetRequiredService<WelcomeBonusExpirer>().RunOnce(TestContext.Current.CancellationToken));

        Assert.Equal((0, 30), (await _api.Balance(await _api.SignUp()), await _api.Balance(await _api.SignUp("698765432"))));
    }

    [Fact]
    public async Task UC105_R2_an_unknown_code_does_not_prevent_signing_up_and_rewards_nobody()
    {
        var access = await _api.SignUp("698765432", "INCONNU9");
        await TopUp(access, "698765432", "key-1");

        Assert.Equal(35, await _api.Balance(access));
        var mine = await _api.Read(access, "/api/v1/me/referral");
        Assert.Equal((8, 0), (mine.GetProperty("code").GetString()!.Length, mine.GetProperty("referredCount").GetInt32()));
    }

    [Fact]
    public async Task UC105_a_returning_account_keeps_its_code_and_does_not_change_referrer()
    {
        var referrer = await _api.SignUp();
        var code = await Code(referrer);
        var other = await _api.SignUp("698765432");
        var ownCode = await Code(other);

        // Se reconnecter avec un code ne rattache pas un compte qui existe déjà.
        _api.Time.Advance(TimeSpan.FromMinutes(5));
        other = await _api.SignUp("698765432", code);

        Assert.Equal(ownCode, await Code(other));
        Assert.Equal(0, (await _api.Read(referrer, "/api/v1/me/referral")).GetProperty("referredCount").GetInt32());
        await _api.Expect(HttpStatusCode.Unauthorized, null, HttpMethod.Get, "/api/v1/me/referral");
    }

    private async Task<string> Code(string access) => (await _api.Read(access, "/api/v1/me/referral")).GetProperty("code").GetString()!;

    /// <summary>Un pack Standard (30 crédits), confirmé par le simulateur, puis l'outbox livrée : achat, récompense, bonus.</summary>
    private async Task TopUp(string access, string nationalNumber, string key)
    {
        await _api.Expect(HttpStatusCode.Created, access, HttpMethod.Post, "/api/v1/me/payments",
            new { packId = "0193f2c0-0000-7000-8000-000000000002", credits = 30, priceMinor = 2_500, method = "mtn_momo", payerNationalNumber = nationalNumber }, key);
        _api.Time.Advance(TimeSpan.FromSeconds(30));
        await _api.Factory.Services.GetRequiredService<PaymentReconciler>().RunOnce(TestContext.Current.CancellationToken);
        await _api.Relay();
        await _api.Relay();
    }
}