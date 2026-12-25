using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;
using CvIa.UnitTests.Builders;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-080 et UC-081 : moyens de paiement, crédits de bienvenue et taux de change réglés par l'admin.</summary>
public sealed class CountryRechargeSettingsTests
{
    private const int Current = ABillingCountry.Version;
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 14, 0, 0, TimeSpan.Zero);
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");

    [Fact]
    public void UC080_R1_R2_a_known_method_is_closed_then_opened_again()
    {
        var country = ABillingCountry.Cameroon();

        Assert.True(country.ClosePaymentMethod(PaymentMethod.OrangeMoney, false, Current, Admin, Now));
        Assert.False(country.Methods[1].IsOpen);
        var closed = Fact(country);
        Assert.Equal(("payment_method.closed", "CM/orange_money"), (closed.Action, closed.TargetId));

        Assert.True(country.OpenPaymentMethod(PaymentMethod.OrangeMoney, Current, Admin, Now));
        Assert.True(country.Methods[1].IsOpen);
        Assert.Equal("payment_method.opened", Fact(country).Action);
    }

    [Fact]
    public void UC080_R1_a_method_unknown_in_the_country_is_not_found()
    {
        var country = BillingCountry.Restore(
            "CM", "XAF", 5, null, [], [new PaymentMethodSetting(PaymentMethod.MtnMomo, "simulator", 1, true)], Current);

        Assert.Throws<PaymentMethodNotFound>(() => country.OpenPaymentMethod(PaymentMethod.OrangeMoney, Current, Admin, Now));
        Assert.Throws<PaymentMethodNotFound>(() => country.ClosePaymentMethod(PaymentMethod.OrangeMoney, true, Current, Admin, Now));
    }

    [Fact]
    public void UC080_R3_closing_the_last_open_method_needs_a_confirmation()
    {
        var country = ABillingCountry.Cameroon(orangeOpen: false);

        Assert.Throws<LastPaymentMethodOpen>(() => country.ClosePaymentMethod(PaymentMethod.MtnMomo, false, Current, Admin, Now));
        Assert.True(country.ClosePaymentMethod(PaymentMethod.MtnMomo, true, Current, Admin, Now));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(21)]
    public void UC081_R1_S2_the_welcome_bonus_stays_between_0_and_20(int credits)
    {
        var country = ABillingCountry.Cameroon();

        Assert.Throws<WelcomeBonusOutOfRange>(() => country.SetWelcomeBonus(credits, Current, Admin, Now));
        Assert.Empty(country.PullEvents());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    public void UC081_R1_R3_S2_zero_and_twenty_are_accepted(int credits)
    {
        var country = ABillingCountry.Cameroon();

        Assert.True(country.SetWelcomeBonus(credits, Current, Admin, Now));

        Assert.Equal(credits, country.WelcomeBonusCredits);
        var fact = Fact(country);
        Assert.Equal(("country.welcome_bonus_set", "CM"), (fact.Action, fact.TargetId));
    }

    [Fact]
    public void RC4_RC5_the_same_setting_changes_nothing_and_an_old_version_is_refused()
    {
        var country = ABillingCountry.Cameroon();

        Assert.False(country.SetWelcomeBonus(5, 0, Admin, Now));
        Assert.False(country.OpenPaymentMethod(PaymentMethod.MtnMomo, 0, Admin, Now));
        Assert.Throws<ConcurrencyConflictError>(() => country.SetWelcomeBonus(10, 0, Admin, Now));
        Assert.Throws<ConcurrencyConflictError>(() => country.ClosePaymentMethod(PaymentMethod.MtnMomo, false, 0, Admin, Now));
        Assert.Empty(country.PullEvents());
    }

    [Fact]
    public void Q13_a_first_rate_is_set_for_a_currency_then_kept_as_it_is()
    {
        var rate = UsdExchangeRate.Unset("XAF");

        Assert.True(rate.Set(600, 0, Admin, Now));

        Assert.Equal((600L, Now), (rate.MinorPerUsd, rate.SetAt));
        var fact = Fact(rate);
        Assert.Equal(("currency.usd_rate_set", "XAF"), (fact.Action, fact.TargetId));
        Assert.False(rate.Set(600, 9, Admin, Now.AddDays(1)));
        Assert.Equal(Now, rate.SetAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_000_000_001)]
    public void Q13_a_rate_outside_its_bounds_is_refused(long minorPerUsd) =>
        Assert.Throws<UsdRateOutOfRange>(() => UsdExchangeRate.Restore("XAF", 600, Now, 2).Set(minorPerUsd, 2, Admin, Now));

    [Fact]
    public void RC5_an_old_rate_version_is_refused() =>
        Assert.Throws<ConcurrencyConflictError>(() => UsdExchangeRate.Restore("XAF", 600, Now, 2).Set(650, 1, Admin, Now));

    private static IAdministrativeAction Fact(Aggregate aggregate) =>
        Assert.IsAssignableFrom<IAdministrativeAction>(Assert.Single(aggregate.PullEvents()));
}