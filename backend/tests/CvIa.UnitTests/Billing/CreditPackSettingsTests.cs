using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;
using CvIa.UnitTests.Builders;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-077 à UC-079 : l'admin crée, règle et retire les packs d'un pays.</summary>
public sealed class CreditPackSettingsTests
{
    private const int Current = ABillingCountry.Version;
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 14, 0, 0, TimeSpan.Zero);
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");
    private static readonly Guid NewPack = Guid.Parse("0193d5a0-0000-7000-8000-000000000050");

    private readonly BillingCountry _cameroon = ABillingCountry.Cameroon();

    [Fact]
    public void UC077_S1_R4_a_new_pack_is_created_off_sale_at_the_end()
    {
        Assert.True(Add());

        var pack = _cameroon.Packs[^1];
        Assert.Equal(new CreditPack(NewPack, "Max", "Max", 50, 4_000, 4, IsOnSale: false), pack);
        var fact = Fact();
        Assert.Equal(("credit_pack.added", NewPack.ToString()), (fact.Action, fact.TargetId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_001)]
    public void UC077_S2_R2_a_pack_has_1_to_1000_credits(int credits)
    {
        Assert.Throws<CreditPackCreditsOutOfRange>(() => Add(credits: credits));
        Assert.Throws<CreditPackCreditsOutOfRange>(() => Revise(ABillingCountry.Pro, credits: credits));

        Assert.Empty(_cameroon.PullEvents());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1_000)]
    public void UC077_S2_R2_the_bounds_are_accepted(int credits) =>
        Assert.True(Add(credits: credits, price: 10_000));

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(1)]
    [InlineData(100_000_001)]
    public void UC077_S2_R2_a_price_neither_gives_credits_away_nor_overflows(long price)
    {
        Assert.Throws<CreditPackPriceInvalid>(() => Add(price: price));
        Assert.Throws<CreditPackPriceInvalid>(() => Revise(ABillingCountry.Pro, price: price));
    }

    [Fact]
    public void RC4_the_same_pack_sent_again_changes_nothing_and_the_same_id_with_another_content_is_refused()
    {
        Add();
        _cameroon.PullEvents();

        Assert.False(Add(version: 0));
        Assert.Throws<UniqueConstraintConflict>(() => Add(price: 4_500));

        Assert.Equal(4, _cameroon.Packs.Count);
        Assert.Empty(_cameroon.PullEvents());
    }

    [Fact]
    public void RC5_a_change_based_on_an_older_version_is_refused()
    {
        Assert.Throws<ConcurrencyConflictError>(() => Add(version: Current - 1));
        Assert.Throws<ConcurrencyConflictError>(() => Revise(ABillingCountry.Standard, price: 3_000, version: Current - 1));
        Assert.Throws<ConcurrencyConflictError>(() => _cameroon.FeaturePack(ABillingCountry.Pro, Current - 1, Admin, Now));
        Assert.Throws<ConcurrencyConflictError>(() => _cameroon.WithdrawPack(ABillingCountry.Pro, false, Current - 1, Admin, Now));
    }

    [Fact]
    public void UC078_R1_a_revision_is_journaled_with_the_changed_values_only()
    {
        Assert.True(Revise(ABillingCountry.Standard, price: 3_000));

        Assert.Equal(3_000, _cameroon.Packs[1].PriceMinor);
        var change = Assert.Single(Fact().Changes);
        Assert.Equal(("price_minor", "2500", "3000"), (change.Field, change.Before, change.After));
    }

    [Fact]
    public void RC4_a_revision_that_changes_nothing_is_accepted_even_from_an_older_version()
    {
        Assert.False(Revise(ABillingCountry.Standard, version: 0));

        Assert.Empty(_cameroon.PullEvents());
    }

    [Theory]
    [InlineData(1, "Pro", "Découverte", "Standard")]
    [InlineData(2, "Découverte", "Pro", "Standard")]
    [InlineData(99, "Découverte", "Standard", "Pro")]
    public void UC078_a_new_position_moves_the_other_packs(int position, string first, string second, string third)
    {
        _cameroon.RevisePack(ABillingCountry.Pro, "Pro", "Pro", 70, 5_000, position, Current, Admin, Now);

        Assert.Equal([first, second, third], _cameroon.Packs.Select(p => p.NameFr));
        Assert.Equal([(short)1, (short)2, (short)3], _cameroon.Packs.Select(p => p.Position));
    }

    [Fact]
    public void UC078_S2_R3_only_one_pack_of_a_country_is_featured()
    {
        Assert.True(_cameroon.FeaturePack(ABillingCountry.Pro, Current, Admin, Now));

        Assert.Equal(ABillingCountry.Pro, _cameroon.FeaturedPackId);
        var change = Assert.Single(Fact().Changes);
        Assert.Equal(
            ("featured_pack_id", ABillingCountry.Standard.ToString(), ABillingCountry.Pro.ToString()),
            (change.Field, change.Before, change.After));
    }

    [Fact]
    public void UC078_R3_no_pack_at_all_can_be_featured()
    {
        Assert.True(_cameroon.FeaturePack(null, Current, Admin, Now));

        Assert.Null(_cameroon.FeaturedPackId);
        Assert.Equal(ABillingCountry.Standard.ToString(), Fact().TargetId);
        Assert.False(_cameroon.FeaturePack(null, 0, Admin, Now));
    }

    [Fact]
    public void A_pack_of_no_such_id_is_not_found()
    {
        var unknown = Guid.CreateVersion7();

        Assert.Throws<CreditPackNotFound>(() => Revise(unknown));
        Assert.Throws<CreditPackNotFound>(() => _cameroon.FeaturePack(unknown, Current, Admin, Now));
        Assert.Throws<CreditPackNotFound>(() => _cameroon.PutPackOnSale(unknown, Current, Admin, Now));
        Assert.Throws<CreditPackNotFound>(() => _cameroon.WithdrawPack(unknown, true, Current, Admin, Now));
    }

    [Fact]
    public void UC079_S3_a_pack_is_withdrawn_and_put_back_at_its_position()
    {
        Assert.True(_cameroon.WithdrawPack(ABillingCountry.Discovery, false, Current, Admin, Now));
        Assert.False(_cameroon.Packs[0].IsOnSale);
        Assert.Equal("credit_pack.withdrawn", Fact().Action);

        Assert.True(_cameroon.PutPackOnSale(ABillingCountry.Discovery, Current, Admin, Now));
        Assert.True(_cameroon.Packs[0].IsOnSale);
        Assert.Equal("credit_pack.put_on_sale", Fact().Action);
        Assert.Equal((short)1, _cameroon.Packs[0].Position);
    }

    [Fact]
    public void UC079_S2_R3_withdrawing_the_last_pack_on_sale_must_be_confirmed()
    {
        var country = ABillingCountry.Cameroon(onSale: ABillingCountry.Standard);

        Assert.Throws<LastCreditPackOnSale>(() => country.WithdrawPack(ABillingCountry.Standard, false, Current, Admin, Now));
        Assert.Empty(country.PullEvents());

        Assert.True(country.WithdrawPack(ABillingCountry.Standard, true, Current, Admin, Now));
        Assert.DoesNotContain(country.Packs, p => p.IsOnSale);
    }

    private IAdministrativeAction Fact() => Assert.IsType<IAdministrativeAction>(Assert.Single(_cameroon.PullEvents()), exactMatch: false);

    private bool Add(int credits = 50, long price = 4_000, int version = Current) =>
        _cameroon.AddPack(NewPack, "Max", " Max ", credits, price, version, Admin, Now);

    // Les valeurs par défaut sont celles du pack visé : seul ce qui est donné change.
    private bool Revise(Guid packId, int? credits = null, long? price = null, int version = Current)
    {
        var pack = _cameroon.Packs.FirstOrDefault(p => p.Id == packId) ?? _cameroon.Packs[0];
        return _cameroon.RevisePack(
            packId, pack.NameFr, pack.NameEn, credits ?? pack.Credits, price ?? pack.PriceMinor, pack.Position, version, Admin, Now);
    }
}