using CvIa.Application.Billing.Queries.GetMyCreditPacks;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-022 : les packs sont ceux du pays du compte, lu par la query d'<c>Identity</c>.</summary>
public sealed class GetMyCreditPacksTests
{
    private static readonly Guid UserId = Guid.CreateVersion7();

    private static readonly CreditPacksReadModel Cameroon = new("XAF",
    [
        new CreditPackReadModel(Guid.CreateVersion7(), "Découverte", 10, 1_000, false),
        new CreditPackReadModel(Guid.CreateVersion7(), "Standard", 30, 2_500, true),
    ]);

    private readonly RecordingQueryDispatcher _queries = new();
    private readonly InMemoryCreditPacksReader _reader = new();

    [Fact]
    public async Task R1_reads_the_packs_of_the_account_country()
    {
        _queries.Answer = _ => Me("CM");
        _reader.ByCountry["CM"] = Cameroon;
        _reader.ByCountry["SN"] = new CreditPacksReadModel("XOF", []);

        var packs = await Handle();

        Assert.Same(Cameroon, packs);
        Assert.Equal(["CM"], _reader.Asked);
        Assert.Equal(["fr"], _reader.Languages);
        var asked = Assert.IsType<GetMeQuery>(Assert.Single(_queries.Sent));
        Assert.Equal(UserId, asked.UserId);
    }

    [Fact]
    public async Task R6_a_country_without_packs_reads_no_currency_and_no_pack()
    {
        _queries.Answer = _ => Me("GA");

        var packs = await Handle();

        Assert.Null(packs.Currency);
        Assert.Empty(packs.Packs);
    }

    private Task<CreditPacksReadModel> Handle() =>
        new GetMyCreditPacksHandler(_queries, _reader).Handle(new GetMyCreditPacksQuery(UserId), TestContext.Current.CancellationToken);

    private static MeReadModel Me(string countryCode) => new(UserId, countryCode, "fr", null, null, false, true, false);
}