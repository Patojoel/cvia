using CvIa.Domain.Ai;

namespace CvIa.UnitTests.Ai;

public sealed class AiCallCostTests
{
    private static readonly AiModelPrice Price = new(100_000, 400_000);

    // R7 : un coût inconnu n'est jamais 0.
    [Theory]
    [InlineData(null, 10L)]
    [InlineData(10L, null)]
    [InlineData(null, null)]
    public void The_cost_is_unknown_when_the_provider_does_not_count_the_tokens(long? input, long? output) =>
        Assert.Null(AiCost.Compute(input, output, Price));

    [Fact]
    public void The_cost_is_unknown_without_a_price_for_the_model() => Assert.Null(AiCost.Compute(3200, 1100, price: null));

    // 3 200 × 0,10 $ + 1 100 × 0,40 $ par million = 320 + 440 micro-dollars.
    [Fact]
    public void The_cost_follows_the_price_of_the_tokens_read_and_written() => Assert.Equal(760, AiCost.Compute(3200, 1100, Price));

    [Fact]
    public void A_fraction_of_a_micro_dollar_is_rounded_up() => Assert.Equal(1, AiCost.Compute(1, 0, Price));
}