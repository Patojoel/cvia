using CvIa.Application.Ai.Commands.RecordAiCall;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Domain.Ai;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Ai;

public sealed class AiCallRecordingTests
{
    private static readonly Guid Awa = Guid.Parse("0193d5a0-0000-7000-8000-00000000000a");
    private static readonly DateTimeOffset Today = new(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryAiCalls _calls = new();
    private readonly RecordingQueryDispatcher _queries = new()
    {
        Answer = _ => new MeReadModel(Awa, "CM", "en", "+237612345678", null, false, false, false),
    };

    private static AiCallResult Letter => new(AiActions.Letter, "model-a", "cv-assistant/v8", AiCallOutcomes.Succeeded, 1_000_000, 0);

    private async Task<AiCall> Record(Guid? userId)
    {
        var handler = new RecordAiCallHandler(_calls, _calls, _queries, new SequentialIdGenerator(), new FakeTimeProvider(Today));
        await handler.Handle(new RecordAiCallCommand(userId, JobId: null, Letter), TestContext.Current.CancellationToken);
        return Assert.Single(_calls.Calls);
    }

    [Fact]
    public async Task A_call_keeps_the_country_and_language_of_the_account()
    {
        var call = await Record(Awa);

        Assert.Equal(new AiCallAccount(Awa, "CM", "en"), call.Account);
        Assert.Equal(Today, call.CalledAt);
    }

    // R4 : le tarif du jour de l'appel ; le tarif à venir ne s'applique pas encore.
    [Fact]
    public async Task A_call_is_priced_with_the_price_in_force_that_day()
    {
        _calls.Price("model-a", Today.AddDays(-30), input: 100_000, output: 400_000);
        _calls.Price("model-a", Today.AddDays(-1), input: 200_000, output: 400_000);
        _calls.Price("model-a", Today.AddDays(1), input: 900_000, output: 400_000);

        Assert.Equal(200_000, (await Record(Awa)).CostUsdMicros);
    }

    [Fact]
    public async Task A_call_for_an_account_that_no_longer_exists_is_kept_without_it()
    {
        _queries.Answer = _ => throw new UserNotFound();

        Assert.Equal(AiCallAccount.Unknown, (await Record(Awa)).Account);
    }

    [Fact]
    public async Task A_call_made_for_no_account_is_kept()
    {
        Assert.Equal(AiCallAccount.Unknown, (await Record(userId: null)).Account);
        Assert.Empty(_queries.Sent);
    }
}