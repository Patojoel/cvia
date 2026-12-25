using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Payments;

namespace CvIa.UnitTests.Builders;

/// <summary>Le Cameroun du seed : trois packs en vente, Standard mis en avant, MTN et Orange ouverts, version 7.</summary>
internal static class ABillingCountry
{
    public const int Version = 7;

    public static readonly Guid Discovery = Guid.Parse("0193f2c0-0000-7000-8000-000000000001");
    public static readonly Guid Standard = Guid.Parse("0193f2c0-0000-7000-8000-000000000002");
    public static readonly Guid Pro = Guid.Parse("0193f2c0-0000-7000-8000-000000000003");

    public static BillingCountry Cameroon(bool mtnOpen = true, bool orangeOpen = true, params Guid[] onSale)
    {
        var selling = onSale.Length == 0 ? [Discovery, Standard, Pro] : onSale;
        return BillingCountry.Restore(
            "CM",
            "XAF",
            welcomeBonusCredits: 5,
            featuredPackId: Standard,
            [
                new CreditPack(Discovery, "Découverte", "Discovery", 10, 1_000, 1, selling.Contains(Discovery)),
                new CreditPack(Standard, "Standard", "Standard", 30, 2_500, 2, selling.Contains(Standard)),
                new CreditPack(Pro, "Pro", "Pro", 70, 5_000, 3, selling.Contains(Pro)),
            ],
            [
                new PaymentMethodSetting(PaymentMethod.MtnMomo, "simulator", 1, mtnOpen),
                new PaymentMethodSetting(PaymentMethod.OrangeMoney, "simulator", 2, orangeOpen),
            ],
            Version);
    }
}