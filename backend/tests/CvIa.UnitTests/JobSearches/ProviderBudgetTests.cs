using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.JobSearches;

/// <summary>UC-121 R10 : le budget gratuit du fournisseur, en dollars. Une recherche coûte au pire 0,15 $.</summary>
public sealed class ProviderBudgetTests
{
    private static readonly DateTimeOffset ReadAt = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset RenewsAt = new(2027, 1, 24, 0, 0, 0, TimeSpan.Zero);
    private static readonly ProviderAllowance Allowance = ProviderAllowance.Of(monthlyBudgetUsd: 5m, searchCostUsd: 0.15m);

    [Theory]
    [InlineData(5, 4.86, 0, false)]
    [InlineData(5, 4.85, 0, true)]
    [InlineData(5, 4.70, 1, true)]
    [InlineData(5, 4.70, 2, false)]
    [InlineData(1, 0.90, 0, false)]
    [InlineData(20, 4.90, 0, false)]
    public void A_search_opens_only_if_what_is_left_pays_it_in_full(double limitUsd, double usedUsd, int launched, bool opens) =>
        Assert.Equal(opens, Budget((decimal)limitUsd, (decimal)usedUsd).Covers(Allowance, launched));

    [Fact]
    public void Amounts_are_rounded_against_us()
    {
        var budget = Budget(limitUsd: 4.9999999m, usedUsd: 0.6743247983053797m);

        Assert.Equal((4_999_999L, 674_325L), (budget.LimitUsdMicros, budget.UsedUsdMicros));
        Assert.Equal(new ProviderAllowance(4_999_999, 150_001), ProviderAllowance.Of(4.9999999m, 0.1500001m));
    }

    [Theory]
    [InlineData(24, true)]
    [InlineData(25, false)]
    public void A_reading_older_than_a_day_says_nothing(int hoursLater, bool known) =>
        Assert.Equal(known, Budget(5, 0).IsKnownAt(ReadAt.AddHours(hoursLater)));

    [Fact]
    public void A_reading_of_the_month_before_says_nothing()
    {
        var budget = ProviderBudget.Read(5, 0, renewsAt: ReadAt.AddHours(2), ReadAt);

        Assert.Equal((true, false), (budget.IsKnownAt(ReadAt.AddHours(1)), budget.IsKnownAt(ReadAt.AddHours(2))));
    }

    [Fact]
    public void The_searches_of_the_ten_minutes_before_the_reading_still_count() =>
        Assert.Equal(new DateTimeOffset(2026, 12, 30, 8, 50, 0, TimeSpan.Zero), Budget(5, 0).CountsSearchesFrom);

    [Fact]
    public void The_search_reopens_the_day_the_budget_is_renewed() =>
        Assert.Equal(new DateOnly(2027, 1, 24), Budget(5, 5).ReopensOn);

    [Fact]
    public void A_huge_spending_closes_without_overflowing() =>
        Assert.False(Budget(5, decimal.MaxValue).Covers(Allowance, 0));

    [Fact]
    public void A_huge_limit_is_kept_at_a_million_dollars()
    {
        var budget = Budget(decimal.MaxValue, 1);

        Assert.Equal(1_000_000_000_000L, budget.LimitUsdMicros);
        Assert.True(budget.Covers(Allowance, 0));
        Assert.Equal(new ProviderAllowance(1_000_000_000_000L, 150_000), ProviderAllowance.Of(decimal.MaxValue, 0.15m));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(5, -1)]
    public void A_negative_amount_closes(int limitUsd, int usedUsd) =>
        Assert.False(Budget(limitUsd, usedUsd).Covers(Allowance, 0));

    private static ProviderBudget Budget(decimal limitUsd, decimal usedUsd) => ProviderBudget.Read(limitUsd, usedUsd, RenewsAt, ReadAt);
}