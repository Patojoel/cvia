using CvIa.Application.Billing.Queries.GetMyCredits;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-021 R12 : un compte sans numéro lit combien de crédits l'attendent, pour que l'écran le lui dise.</summary>
public sealed class GetMyCreditsTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    private readonly RecordingQueryDispatcher _queries = new();
    private readonly InMemoryMyCreditsReader _reader = new();
    private readonly InMemoryWelcomeBonusSettings _settings = new();

    [Fact]
    public async Task R12_an_account_without_a_number_reads_the_credits_its_country_offers()
    {
        _queries.Answer = _ => Me("CM", phoneNumber: null);
        _settings.With("CM", 5).With("SN", 3);

        var credits = await Handle();

        Assert.Equal(0, credits.Balance);
        Assert.Equal(5, credits.PendingWelcomeBonus);
        Assert.Equal(UserId, Assert.IsType<GetMeQuery>(Assert.Single(_queries.Sent)).UserId);
    }

    [Fact]
    public async Task R12_an_account_with_a_number_has_nothing_left_to_receive()
    {
        _queries.Answer = _ => Me("CM", "+237612345678");
        _settings.With("CM", 5);
        _reader.ByUser[UserId] = new MyCreditsReadModel(4, 4, [], 0);

        var credits = await Handle();

        Assert.Equal(4, credits.Balance);
        Assert.Equal(4, credits.Offered);
        Assert.Equal(0, credits.PendingWelcomeBonus);
    }

    [Fact]
    public async Task R3_R12_a_country_that_offers_nothing_promises_nothing()
    {
        _queries.Answer = _ => Me("GA", phoneNumber: null);

        Assert.Equal(0, (await Handle()).PendingWelcomeBonus);
    }

    private Task<MyCreditsReadModel> Handle() =>
        new GetMyCreditsHandler(_queries, _reader, _settings)
            .Handle(new GetMyCreditsQuery(UserId), TestContext.Current.CancellationToken);

    private static MeReadModel Me(string countryCode, string? phoneNumber) =>
        new(UserId, countryCode, "fr", phoneNumber, null, false, true, false);
}